using HSL_Controls.PLC;
using HslCommunication;
using HslCommunication.LogNet;
using HslCommunication.ModBus;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
 using System.Threading;
using  LogProject;

namespace HSL_Controls
{
    public partial class Form1 : Form
    {


        /// <summary>
        /// 日志记录
        /// </summary>
        //ILogNet logNet = new LogNetSingle(AppDomain.CurrentDomain.BaseDirectory+"\\log.txt");
        ImageList imageList = new ImageList();
        enum LogType
        {
            Info,
            Warning,
            Error
        }
        public Form1()
        {
            InitializeComponent();
            imageList.ImageSize = new Size(16, 16);

            listView1.View = View.Details;

            imageList.Images.Add(Properties.Resources.info);    // index = 0
            imageList.Images.Add(Properties.Resources.warning);    // index = 1
            imageList.Images.Add(Properties.Resources.error);   // index = 2

            listView1.SmallImageList = imageList;

        }

        private Thread t1;
        private void btn_PLC_connect_Click(object sender, EventArgs e)
        {
            LogServe.Instance.Write("连接PLC");
            if (string.IsNullOrEmpty(text_PLC_IP.Text))
            {
                text_PLC_IP.Focus();
                //logNet.WriteWarn($"请输入IP地址");
                MessageBox.Show("请输入PLC的IP地址");
                Addlog(LogType.Warning, "请输入PLC的IP地址");
                return;
            }
            if (string.IsNullOrEmpty(text_PLC_Port.Text))
            {
                text_PLC_Port.Focus();
                MessageBox.Show("请输入PLC的端口号");
                Addlog(LogType.Warning, "请输入PLC的端口号");
                return;
            }

            bool result = PLCHelper.GetIntance.Initialize(text_PLC_IP.Text);

            if (result)
            {
                MessageBox.Show("PLC连接成功");
                Addlog(LogType.Info, "PLC连接成功");
                t1  = new Thread(readPLC);
                t1.Name  = "PLC读取线程";
                t1.IsBackground = true;
                t1.Start();
                LogServe.Instance.Write("连接PLC成功");
            }
            else
            {
                MessageBox.Show("PLC连接失败");
                Addlog(LogType.Error, "PLC连接失败");
                LogServe.Instance.Write("连接PLC失败");
            }
        }

        private void btn_readFR_Click(object sender, EventArgs e)
        {
            if (!PLCHelper.GetIntance.isConnected)
            {
                MessageBox.Show("PLC未连接，请先连接PLC");
                Addlog(LogType.Info, "PLC未连接，请先连接PLC");
                return;
            }

            // 当前读取操作的代码 The code for the current read operation
            OperateResult<short> read = PLCHelper.GetIntance.modbus.ReadInt16("102");
            if (read.IsSuccess)
            {
                text_readFR.Text = read.Content.ToString();
                Console.WriteLine("Read [102] Success, Value: " + read.Content);
            }
            else
            {
                Console.WriteLine("Read [102] failed: " + read.Message);
            }
        }

        private void btn_writeFR_Click(object sender, EventArgs e)
        {
            if (!PLCHelper.GetIntance.isConnected)
            {
                MessageBox.Show("PLC未连接，请先连接PLC");
                Addlog(LogType.Info, "PLC未连接，请先连接PLC");
                return;
            }

            // 当前写入操作的代码 The code for the current write operation
            OperateResult write = PLCHelper.GetIntance.modbus.Write("102", short.Parse(text_writeFR.Text));
            if (write.IsSuccess)
            {
               // text_writeFR.Text = write.ToString();
                Console.WriteLine("Write [102] success");
            }
            else
            {
                Console.WriteLine("Write [102] failed: " + write.Message);
            }
        }

        private void pic_close_Click(object sender, EventArgs e)
        {
            if  (MessageBox.Show("是否关闭软件？", "提示", MessageBoxButtons.YesNo,MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                try
                {
                    PLCHelper.GetIntance.Close();
                    //关闭当前窗体
                    //this.Close();
                    //退出程序，但是不退出进程
                    //Application.Exit();
                    // 退出进程，并释放所有资源
                    Environment.Exit(0);
                }
                catch (Exception)
                {

                    return;
                }
            }
        }

        private void readPLC()
        {
            while  (PLCHelper.GetIntance .isConnected)
            {
                //读取急停 X11
                OperateResult<bool[]>readResult =  PLCHelper.GetIntance.modbus.ReadDiscrete("1200",11);
                //读取变频器状态 D100
                OperateResult <int> read = PLCHelper.GetIntance.modbus.ReadInt32("100");

                OperateResult<short> readbpq = PLCHelper.GetIntance.modbus.ReadInt16("106");
                //读取使能状态  M5
                OperateResult<bool> readBool_SE =  PLCHelper.GetIntance.modbus.ReadBool("2010");
                //读取 报警状态  M4
                OperateResult<bool>readBool_alm =  PLCHelper.GetIntance.modbus.ReadBool("2004");

                //OperateResult<bool[]>readBool_Auto =  PLCHelper.GetIntance.modbus.ReadDiscrete("1200",10);
                //OperateResult <bool>readBool_PL =  PLCHelper.GetIntance.modbus.ReadBool("1202");
                //OperateResult <bool>readBool_Home =  PLCHelper.GetIntance.modbus.ReadBool("1203");
                //OperateResult <bool>readBool_NL =  PLCHelper.GetIntance.modbus.ReadBool("1204");
                OperateResult <bool>readBool_CUCD =  PLCHelper.GetIntance.modbus.ReadBool("5");
                OperateResult  <bool>readBool_VAC =  PLCHelper.GetIntance.modbus.ReadBool("6");
                //产品位置
                OperateResult<bool[]> readBool_loc = PLCHelper.GetIntance.modbus.ReadBool("2200",6);

                OperateResult<float>readACT = PLCHelper.GetIntance.modbus.ReadFloat("200");
                OperateResult<float[]> readACS = PLCHelper.GetIntance.modbus.ReadFloat("200",14);

                OperateResult<float[]> readLP = PLCHelper.GetIntance.modbus.ReadFloat("200", 10);
                try
                {
                    this.BeginInvoke(new Action(() =>
                    {
                       lab_EMO.LightColor = readResult.Content[9] ? Color.Green : Color.Red;
                        //()内优先执行，三元表达式： =1则为green  否则为red
                       lab_VFD.LightColor = (read.Content==1||read.Content==5)? Color.Green : Color.Red;
                       lab_SE.LightColor = readBool_SE.Content  ? Color.Green : Color.Red;
                       lab_ALM .LightColor = readBool_alm.Content ? Color.Green : Color.Red;

                       lab_Auto .LightColor = readResult.Content[8] ? Color.Green : Color.Red;
                       lab_PL .LightColor = readResult.Content[2] ? Color.Green : Color.Red;
                       lab_Home .LightColor = readResult.Content[3] ? Color.Green : Color.Red;
                       lab_NL .LightColor = readResult.Content[4] ? Color.Green : Color.Red;
                       lab_CUCD .LightColor = readBool_CUCD.Content ? Color.Green : Color.Red;
                       lab_VAC .LightColor = readBool_VAC.Content ? Color.Green : Color.Red;

                        hslGauge1.Value = readbpq.Content;
                    } ));

                    this.BeginInvoke(new Action(() =>
                    {
                        lab_loc1.BackColor = readBool_loc.Content[0] ? Color.Green : Color.Red;
                        lab_loc2.BackColor = readBool_loc.Content[1] ? Color.Green : Color.Red;
                        lab_loc3.BackColor = readBool_loc.Content[2] ? Color.Green : Color.Red;
                        lab_loc4.BackColor = readBool_loc.Content[3] ? Color.Green : Color.Red;
                        lab_loc5.BackColor = readBool_loc.Content[4] ? Color.Green : Color.Red;
                        lab_loc6.BackColor = readBool_loc.Content[5] ? Color.Green : Color.Red;

                        text_ACT.Text = readACT.Content.ToString();
                        text_ACS.Text = readACS.Content[6].ToString();
                        text_TP.Text = readACS.Content[7].ToString();
                        text_AV.Text = text_ACS.Text;

                        text_L_INIT.Text = readLP.Content[3].ToString();
                        text_R_INIT.Text = readLP.Content[5].ToString();
                    }));


                }
                catch (Exception ex)
                {

                    Debug .WriteLine("PLC读取数据失败：" + ex.Message);
                    Addlog(LogType.Error, "PLC读取数据失败");
                }
            }
        }

        /// <summary>
        /// 最小化窗体
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void pic_mini_Click(object sender, EventArgs e)
        {
            this .WindowState = FormWindowState.Minimized;
        }

        private bool isDragging = false;
        /// <summary>
        ///  窗体拖动的起始位置
        /// </summary>
        private Point dragStart;

        private void panel1_MouseDown(object sender, MouseEventArgs e)
        {           
            if (e.Button == MouseButtons.Left)
            {
                isDragging = true;
                dragStart = new Point(e.X, e.Y);
            }
        }

        private void panel1_MouseMove(object sender, MouseEventArgs e)
        {
            if (isDragging)
            {
                //将指定工作区的坐标转换为屏幕坐标
                Point currentPosition = PointToScreen(new Point(e.X, e.Y));

                Location = new Point(currentPosition.X - dragStart.X, currentPosition.Y - dragStart.Y);

            }
        }

        private void panel1_MouseUp(object sender, MouseEventArgs e)
        {
            //释放标志位，不能在移动窗体
            isDragging = false;
        }

        private void pic_left_MouseDown(object sender, MouseEventArgs e)
        {
            if (!PLCHelper.GetIntance.isConnected)
            {
                MessageBox.Show("PLC未连接，请先连接PLC");
                Addlog(LogType.Info, "PLC未连接，请先连接PLC");
                return;
            }
            PictureBox action = sender as PictureBox;
            PLCHelper.GetIntance.modbus.Write(action.Tag.ToString(),false);
        }

        private void pic_left_MouseUp(object sender, MouseEventArgs e)
        {
            PictureBox action = sender as PictureBox;
            PLCHelper.GetIntance.modbus.Write(action.Tag.ToString(), true);
        }

        bool C  = false;

        private void btn_LOP_Click(object sender, EventArgs e)
        {
            if (!PLCHelper.GetIntance.isConnected)
            {
                MessageBox.Show("PLC未连接，请先连接PLC");
                Addlog(LogType.Info, "PLC未连接，请先连接PLC");
                return;
            }

            if (C)
            {
                PLCHelper.GetIntance.modbus.Write("2110",false);
                C = false;
            }
            else
            {
                PLCHelper.GetIntance.modbus.Write("2110", true);
                C = true;
            }
        }

        private void btn_ROP_Click(object sender, EventArgs e)
        {
            if (!PLCHelper.GetIntance.isConnected)
            {
                MessageBox.Show("PLC未连接，请先连接PLC");
                Addlog(LogType.Info, "PLC未连接，请先连接PLC");
                return;
            }

            if (C)
            {
                PLCHelper.GetIntance.modbus.Write("2111", false);
                C = false;
            }
            else
            {
                PLCHelper.GetIntance.modbus.Write("2111", true);
                C = true;
            }
        }

        private void pic_home_Click(object sender, EventArgs e)
        {
            if (!PLCHelper.GetIntance.isConnected)
            {
                MessageBox.Show("PLC未连接，请先连接PLC");
                Addlog(LogType.Info, "PLC未连接，请先连接PLC");
                return;
            }
            if (C)
            {
                PLCHelper.GetIntance.modbus.Write("2130", true);
                C = true;
            }
        }

        private void hslPlay1_OnPlayChanged(object arg1, bool arg2)
        {

            if (arg2)
            {
                OperateResult write = PLCHelper.GetIntance.modbus.Write("100", short.Parse("1"));
                if (write.IsSuccess)
                {
                    Console.WriteLine("Write [100] success");
                }
                else
                {
                    Console.WriteLine("Write [100] failed: " + write.Message);
                }
                MessageBox.Show("变频器已打开");
                Addlog(LogType.Info, "变频器已打开");
                arg2 = false;
            }
            else
            {
                OperateResult write = PLCHelper.GetIntance.modbus.Write("100", short.Parse("5"));
                if (write.IsSuccess)
                {
                    Console.WriteLine("Write [100] success");
                }
                else
                {
                    Console.WriteLine("Write [100] failed: " + write.Message);
                }
                MessageBox.Show("变频器已关闭");
                Addlog(LogType.Info, "变频器已关闭");
                arg2 = true;
            }
        }
        private int CurrentRealTimePosition;

        private bool SJ;
        private void btn_LTC_Click(object sender, EventArgs e)
        {
            if (!PLCHelper.GetIntance.isConnected)
            {
                MessageBox.Show("PLC未连接，请先连接PLC");
                Addlog(LogType.Info, "PLC未连接，请先连接PLC");
                return;
            }

            if (SJ)
            {
                PLCHelper.GetIntance.modbus.Write("2104", false);
                SJ = false;
            }
            else
            {
                PLCHelper.GetIntance.modbus.Write("2104", true);
                SJ = true;
            }
        }

        private void btn_RTC_Click(object sender, EventArgs e)
        {
            if (!PLCHelper.GetIntance.isConnected)
            {
                MessageBox.Show("PLC未连接，请先连接PLC");
                Addlog(LogType.Info, "PLC未连接，请先连接PLC");
                return;
            }
            if (SJ)
            {
                PLCHelper.GetIntance.modbus.Write("2106", false);
                SJ = false;
            }
            else
            {
                PLCHelper.GetIntance.modbus.Write("2106", true);
                SJ = true;
            }
        }

        private bool DW;
        private void btn_LPOS_Click(object sender, EventArgs e)
        {
            if (!PLCHelper.GetIntance.isConnected)
            {
                MessageBox.Show("PLC未连接，请先连接PLC");
                Addlog(LogType.Info, "PLC未连接，请先连接PLC");
                return;
            }
            if (DW)
            {
                PLCHelper.GetIntance.modbus.Write("2107", false);
                DW = false;
            }
            else
            {
                PLCHelper.GetIntance.modbus.Write("2107", true);
                DW = true;
            }
        }

        private void btn_RPOS_Click(object sender, EventArgs e)
        {
            if (!PLCHelper.GetIntance.isConnected)
            {
                MessageBox.Show("PLC未连接，请先连接PLC");
                Addlog(LogType.Info, "PLC未连接，请先连接PLC");
                return;
            }
            if (DW)
            {
                PLCHelper.GetIntance.modbus.Write("2108", false);
                DW = false;
            }
            else
            {
                PLCHelper.GetIntance.modbus.Write("2108", true);
                DW = true;
            }
        }

        private string CurrentTime
        {
            get { return DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss"); }
        }

        private void Addlog(int index, string log)
        {
            // 【步骤1】检查是否需要跨线程调用
            // InvokeRequired = "是否需要传话？"
            // true = 当前在后台线程，需要传话给主线程
            // false = 当前在主线程，可以直接操作
            if (this.listView1.InvokeRequired)
            {
                // 【步骤2】在后台线程中：使用Invoke"传话"给主线程
                // Invoke的作用：让主线程暂停当前工作，执行这段代码，然后继续
                // new Action(() => { ... }) = 一个"任务清单"，告诉主线程要做什么
                this.listView1.Invoke(new Action(() =>
                {
                    AddlogInternal(index, log);
                }));
            }
            else
            {
                AddlogInternal(index, log);
            }
        }

        private void AddlogInternal(int index, string log)
        {
            ListViewItem item = new ListViewItem("", index); // 图标列
            item.SubItems.Add(CurrentTime);                  // 时间列
            item.SubItems.Add(log);                          // 内容列

            // 可选：颜色
            if (index == 0) item.ForeColor = Color.Blue;
            if (index == 1) item.ForeColor = Color.Black;
            if (index == 2) item.ForeColor = Color.Red;

            listView1.Items.Insert(0, item);
        }

        private void Addlog(LogType type, string log)
        {
            int index;

            switch (type)
            {
                case LogType.Info:
                    index = 0;
                    break;
                case LogType.Warning:
                    index = 1;
                    break;
                case LogType.Error:
                    index = 2;
                    break;
                default:
                    index = 0;
                    break;
            }
            Addlog(index, log);
        }

        private void btn_LTC_MouseDown(object sender, MouseEventArgs e)
        {
            Button SJQ = sender as Button;
            PLCHelper.GetIntance.modbus.Write(SJQ.Tag.ToString(), true);
        }

        private void btn_LTC_MouseUp(object sender, MouseEventArgs e)
        {
            Button SJQ = sender as Button;
            PLCHelper.GetIntance.modbus.Write(SJQ.Tag.ToString(), false);
        }

        private bool st = true;
        private void btn_SD_Click(object sender, EventArgs e)
        {

            if (PLCHelper.GetIntance.isConnected)
            {
                if (st)
                {
                    OperateResult writestart = PLCHelper.GetIntance.modbus.Write("2105", true);
                    Console.WriteLine("Write [2105] success");
                    st = false;
                    btn_SD.BackColor = Color.Green;
                    btn_SD.Text = "手动开";
                }
                else
                {
                    OperateResult writestart = PLCHelper.GetIntance.modbus.Write("2105", false);
                    Console.WriteLine("Write [2105] success");
                    st = true;
                    btn_SD.BackColor = Color.Red;
                    btn_SD.Text = "手动关";
                }
            }

            else
            {
                MessageBox.Show("请先连接PLC!");
                Addlog(LogType.Warning, "请先连接PLC!");
            }
        }
    }
}
