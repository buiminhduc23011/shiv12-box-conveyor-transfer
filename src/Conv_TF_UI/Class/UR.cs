using Modbus.Device;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Conv_TF_UI.Class
{
    
    public class DataUr
    {
        
        public int Ur_Control { get; set; }
        public int Coditon_Ur { get; set; } 
        public int Mode_Product { get; set; }
    }
    public static class Data
    {
        public static DataUr Ur1 { get; set; }
        public static DataUr Ur2 { get; set; }
    }

    public class UR
    {
        public bool isConnect {  get; set; }

        /// <summary>
        /// Kết nối Modbus TCP tới robot với timeout ngắn, không treo thread khi IP không tới được.
        /// Caller giữ TcpClient/IModbusMaster và chỉ gọi lại hàm này khi mất kết nối.
        /// </summary>
        public void Connect_Ur(string IP, int Port, TcpClient tcpClient, out IModbusMaster Client)
        {
            Client = null;
            isConnect = false;

            if (string.IsNullOrWhiteSpace(IP) || Port < 1 || Port > 65535)
            {
                return;
            }

            try
            {
                using (var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(2000)))
                {
                    tcpClient.ConnectAsync(IP, Port, cts.Token).GetAwaiter().GetResult();
                }

                if (tcpClient.Connected)
                {
                    NetworkStream stream = tcpClient.GetStream();
                    stream.ReadTimeout = 1000;
                    stream.WriteTimeout = 1000;
                    Client = ModbusIpMaster.CreateIp(tcpClient);
                    isConnect = true;
                }
            }
            catch (OperationCanceledException)
            {
                isConnect = false;
            }
            catch (Exception)
            {
                isConnect = false;
            }
        }

        public DataUr Data(bool IsConnect, IModbusMaster Client, ushort startAddress, ushort numRegisters, ushort Codition)
        {
            DataUr dataUr = new DataUr();
            if (IsConnect && Client != null)
            {
                // Lỗi đọc/ghi sẽ ném ra cho thread gọi biết để đóng và kết nối lại, thay vì swallow mãi.
                ushort[] data = Client.ReadHoldingRegisters(1, startAddress, numRegisters);
                dataUr.Ur_Control = data[0];
                dataUr.Coditon_Ur = data[3];
                dataUr.Mode_Product = data[2];
                Client.WriteSingleRegister(1, 203, Codition);
            }
            return dataUr;
        }
    }
}
