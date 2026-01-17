using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace LogProject
{
    public class LogServe
    {
        /// <summary>
        /// 专门给多线程用的队列，用于存储日志信息
        /// </summary>
        private ConcurrentQueue<LogInfo> queque = new ConcurrentQueue<LogInfo>();
        /// <summary>
        /// 声明一个线程任务，用于处理日志信息
        /// </summary>
        private Task doWorkTask;
        /// <summary>
        /// 程序第一次用到 LogServe 时，自动执行 new LogServe()，全程序只有一个 Instance
        /// 属于饿汉式单例
        /// </summary>
        public static LogServe Instance { get; private set; } = new LogServe();
        /// <summary>
        /// 私有化构造函数，单例的必要条件
        /// </summary>
        public LogServe()
        {
            if (Instance != null)
            {
                return;
            }

            doWorkTask = Task.Run(() => doWork());
            //等待任务启动成功
            while (true)
            {
                // 判断任务是否启动成功
                if (doWorkTask.Status == TaskStatus.Running)
                {
                    break;
                }
                Thread.Sleep(100);
            }
        }

        private void doWork()
        {
            while (true)
            {
                int failCount = 0;
                if (queque.Count > 0)
                {
                    queque.TryDequeue(out LogInfo logInfo);

                    Debug.WriteLine(logInfo.Line);

                Retry: try
                    {
                        using (StreamWriter sw = new StreamWriter(logInfo.Path, true, Encoding.UTF8))
                        {
                            sw.WriteLine(logInfo.Line);
                        }
                    }
                    catch (Exception ex)
                    {
                        failCount++;
                        if (failCount < 10)
                        {
                            Debug.WriteLine(ex.Message);
                            Thread.Sleep(100);
                            goto Retry;
                        }
                        else
                        {
                            //要么放弃，要么重试，要么通知管理员，或者点亮三色灯
                            Debug.WriteLine("超过次数：" + ex.Message + "写入的内容" + logInfo.Line);
                        }
                    }
                }
            }
        }

        //private string LogPath = @"D:\Log\";
        private string LogPath = AppDomain.CurrentDomain.BaseDirectory;

        private object obj = new object();

        /// <summary>
        /// 写入的内容
        /// </summary>
        /// <param name="msg"></param>
        public void Write(string msg)
        {
            string fileName = $"{LogPath}{DateTime.Now:yyyy-MM}\\{DateTime.Now:yyyy-MM-dd}_Loginfo.txt ";
            if (!Directory.Exists(fileName.Substring(0, fileName.LastIndexOf("\\"))))
            {
                Directory.CreateDirectory(fileName.Substring(0, fileName.LastIndexOf("\\")));
            }
            msg = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} =>   {msg}";
            WriteLine(fileName, msg);
        }
        public void WriteLine(string path, string line)
        {
            lock (obj)
            {
                LogInfo logInfo = new LogInfo();
                logInfo.Path = path;
                logInfo.Line = line;
                this.queque.Enqueue(logInfo);
            }
        }


    }
}
