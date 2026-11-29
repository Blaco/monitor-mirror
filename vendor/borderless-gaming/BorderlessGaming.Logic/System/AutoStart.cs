using System;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32.TaskScheduler;

namespace BorderlessGaming.Logic.System
{
    public static class AutoStart
    {
        private static readonly string _taskName = "Active Monitor Mirror - Borderless Gaming";

        public static void Setup(bool setup)
        {

            if (setup)
            {
                CreateEntry();
            }
            else
            {
                DeleteStartup();
            }
        }

        private static void DeleteStartup()
        {
            using (var sched = new TaskService())
            {
                var t = sched.GetTask(_taskName);
                var taskExists = t != null;
                if (taskExists)
                {
                    sched.RootFolder.DeleteTask(_taskName, false);
                }
            }
        }


        private static void CreateEntry()
        {
            try
            {
                using (var sched = new TaskService())
                {
                    var t = sched.GetTask(_taskName);
                    var taskExists = t != null;
                    if (taskExists)
                    {
                        return;
                    }
                    var td = TaskService.Instance.NewTask();
                    td.Principal.RunLevel = TaskRunLevel.LUA;
                    td.RegistrationInfo.Author = "Andrew Sampson";
                    td.RegistrationInfo.Date = new DateTime();
                    td.RegistrationInfo.Description = "Starts Borderless Gaming when booting.";
                    //wait 10 seconds until after login is complete to boot
                    var logT = new LogonTrigger {Delay = new TimeSpan(0, 0, 0, 10)};
                    td.Triggers.Add(logT);
                    td.Actions.Add(new ExecAction(AppEnvironment.Path, "--borderless-startup", null));
                    td.Settings.DisallowStartIfOnBatteries = false;
                    td.Settings.StopIfGoingOnBatteries = false;
                    TaskService.Instance.RootFolder.RegisterTaskDefinition(_taskName, td);
                    Console.WriteLine("Task Registered");
                }
            }
            catch (Exception)
            {
                //  MessageBox.Show(ex.Message);
            }
        }
    }
}