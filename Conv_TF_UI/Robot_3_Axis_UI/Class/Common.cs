using System;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Linq;

namespace Conv_TF_UI.Class
{
    public static class Common
    {
        public static string GetMacAddress()
        {
            if (_macAddress != null)
            {
                return _macAddress;
            }

            string macAddress = "";
            foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.OperationalStatus == OperationalStatus.Up && !nic.Description.ToLower().Contains("virtual") && !nic.Description.ToLower().Contains("pseudo"))
                {
                    if (nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211) // Check if it's a Wi-Fi interface
                    {
                        byte[] macBytes = nic.GetPhysicalAddress().GetAddressBytes();
                        macAddress = string.Join(":", macBytes.Select(b => b.ToString("X2")));
                        break;
                    }

                }
            }
            if (!string.IsNullOrEmpty(macAddress))
            {
                _macAddress = macAddress;
            }
            return macAddress;
        }

        private static string _macAddress;
        public static string Port_QR_1;
        public static string IP_Robot_1;
        public static int Port_Robot_1;
        public static string ID_Robot_1;
        //
        public static string Port_QR_2;
        public static string IP_Robot_2;
        public static int Port_Robot_2;
        public static string ID_Robot_2;
        //
        public static string IP_PLC;
        public static int Port_PLC;
        //
        public static string IP_Server;
        public static int Port_Server;
        //
        public static string DataQR1;
        public static string DataQR1_;
        public static string DataQR2;
        public static string DataQR2_;


        public static void Init()
        {
            try
            {
                AppDatabase.Initialize();
                Dictionary<string, string> settings = AppDatabase.GetAllSettings();

                Port_QR_1 = GetString(settings, "Port_QR_1");
                IP_Robot_1 = GetString(settings, "IP_Robot_1");
                Port_Robot_1 = GetInt(settings, "Port_Port_1");
                ID_Robot_1 = GetString(settings, "IDUR1");
                //
                Port_QR_2 = GetString(settings, "Port_QR_2");
                IP_Robot_2 = GetString(settings, "IP_Robot_2");
                Port_Robot_2 = GetInt(settings, "Port_Port_2");
                ID_Robot_2 = GetString(settings, "IDUR2");
                //
                IP_PLC = GetString(settings, "IP_PLC");
                Port_PLC = GetInt(settings, "Port_PLC");
                //
                IP_Server = GetString(settings, "IP_Server");
                Port_Server = GetInt(settings, "Port_Server");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error: " + ex.Message);
            }
        }

        private static string GetString(Dictionary<string, string> settings, string key)
        {
            return settings.TryGetValue(key, out string value) ? value : string.Empty;
        }

        private static int GetInt(Dictionary<string, string> settings, string key)
        {
            return settings.TryGetValue(key, out string value) && int.TryParse(value, out int parsed)
                ? parsed
                : 0;
        }
    }
}
