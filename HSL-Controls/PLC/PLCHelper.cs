using HslCommunication;
using HslCommunication.Core.Address;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace HSL_Controls.PLC
{
    public class PLCHelper
    {
       private PLCHelper( )
       {

       }

        /// <summary>
        /// 单例 volatile 确保内存的可见性
        /// </summary>
        private static volatile PLCHelper instance;

        private static object LockObject  = new object();

        public static PLCHelper GetIntance
        {
            get
            {
                if (instance == null)
                {
                    //Lock 钥匙锁 谁拿到钥匙，谁就进入（双重锁）
                    lock (LockObject)
                    {
                        if (instance == null)
                        {
                            instance = new PLCHelper();
                        }
                    }
                }
                return instance;
            }
        }
        /// <summary>
        /// 标志位，标志是否连接成功
        /// </summary>
        public bool isConnected;
        /// <summary>
        /// modbus对象
        /// </summary>
        public HslCommunication.ModBus.ModbusTcpNet modbus;

        /// <summary>
        /// 初始化
        /// </summary>
        /// <param name="IPAddress">ip地址</param>
        /// <param name="port">端口</param>
        /// <returns></returns>
        public bool Initialize(string IPAddress, int port = 502)
        {
            try
            {
                if (isConnected)
                {
                    // 已经连接
                    return true;
                }

                modbus = new HslCommunication.ModBus.ModbusTcpNet();
                modbus.Station = 1;
                modbus.AddressStartWithZero = true;
                modbus.IsCheckMessageId = true;
                modbus.IsStringReverse = false;
                modbus.DataFormat = HslCommunication.Core.DataFormat.ABCD;
                modbus.BroadcastStation = -1;
                modbus.CommunicationPipe = new HslCommunication.Core.Pipe.PipeTcpNet("192.168.1.10", 502)
                {
                    ConnectTimeOut = 5000,    // 连接超时时间，单位毫秒
                    ReceiveTimeOut = 10000,    // 接收设备数据反馈的超时时间
                    SleepTime = 0,
                    SocketKeepAliveTime = -1,
                    IsPersistentConnection = true,
                };

                OperateResult result = modbus.ConnectServer();
                if (result.IsSuccess)
                {
                    isConnected = result.IsSuccess;
                    return true;
                }
                else
                {
                    isConnected = result.IsSuccess;
                    return false;
                }

            }
            catch (Exception ex)
            {
                Debug.WriteLine("PLC初始化失败：" + ex.Message);
                return false;

            }
        }

        public void Close()
        {

            try
            {
                if (modbus != null)
                {
                    modbus.ConnectClose();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("PLC关闭失败：" + ex.Message);
            }
        }


    }
}
