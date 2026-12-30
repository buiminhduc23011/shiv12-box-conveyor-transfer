using DBI.Drivers.Modbus.Comm;
using DBI.Drivers.Modbus.TCP;
using System;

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

        // Giá trị đã ghi thành công vào HR203; null sau khi kết nối lại để buộc ghi đồng bộ lần đầu.
        private ushort? _lastCodition;

        /// <summary>
        /// Kết nối Modbus TCP tới robot (DBI.Drivers.Modbus) với timeout ngắn, không treo thread khi IP không tới được.
        /// Caller giữ ModbusTCPMaster và chỉ gọi lại hàm này khi mất kết nối.
        /// </summary>
        public void Connect_Ur(string IP, int Port, out ModbusTCPMaster Client)
        {
            Client = null;
            isConnect = false;
            _lastCodition = null;

            if (string.IsNullOrWhiteSpace(IP) || Port < 1 || Port > 65535)
            {
                return;
            }

            ModbusTCPMaster client = null;
            try
            {
                var options = new ModbusConnectionOptions
                {
                    ConnectTimeoutMs = 2000,
                    ResponseTimeoutMs = 1000,
                };
                client = new ModbusTCPMaster(IP, Port, options);
                client.Connect();
                if (client.IsConnected)
                {
                    Client = client;
                    isConnect = true;
                    return;
                }
            }
            catch (Exception)
            {
                isConnect = false;
            }

            try
            {
                client?.Dispose();
            }
            catch
            {
                // Bỏ qua lỗi giải phóng client chưa kết nối được.
            }
        }

        public DataUr Data(bool IsConnect, ModbusTCPMaster Client, ushort startAddress, ushort numRegisters, ushort Codition)
        {
            DataUr dataUr = new DataUr();
            if (IsConnect && Client != null)
            {
                // Lỗi đọc/ghi sẽ ném ra cho thread gọi biết để đóng và kết nối lại, thay vì swallow mãi.
                ushort[] data = Client.ReadHoldingRegisters(1, startAddress, numRegisters);
                dataUr.Ur_Control = data[0];
                dataUr.Coditon_Ur = data[3];
                dataUr.Mode_Product = data[2];
                // Modbus giữ giá trị thanh ghi nên chỉ cần ghi khi Codition thay đổi.
                if (_lastCodition != Codition)
                {
                    Client.WriteSingleRegister(1, 203, Codition);
                    _lastCodition = Codition;
                }
            }
            return dataUr;
        }
    }
}
