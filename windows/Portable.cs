using System;
using System.Drawing;
using System.Windows.Forms;
using System.Reflection;

[assembly: AssemblyTitle("Snowstar Pet")]
[assembly: AssemblyProduct("Snowstar Pet for Antigravity")]
[assembly: AssemblyVersion("2.1.0.0")]

namespace Snowstar {
    // The portable version never writes settings, registers a startup entry,
    // loads a wallpaper, or asks for the Antigravity profile directory.
    internal sealed class Portable : IDisposable {
        private readonly Companion app;
        private readonly NotifyIcon tray;
        private readonly ContextMenuStrip menu;
        private readonly ToolStripMenuItem hide, sleep, snow;
        private readonly ToolStripMenuItem[] sizes=new ToolStripMenuItem[3];
        private readonly Icon icon;
        private bool disposed;

        public Portable(Companion companion, bool sidecar) {
            app=companion;
            menu=new ContextMenuStrip();
            menu.ShowImageMargin=true;
            menu.Items.Add(new ToolStripMenuItem("星雪猫娘 · 独立版"){Enabled=false});
            menu.Items.Add(new ToolStripSeparator());
            hide=Item("隐藏猫娘",delegate {app.Hidden=!app.Hidden;});
            sleep=Item("打个盹",delegate {app.motion.Sleep(!app.motion.Sleeping);});
            snow=Item("显示脚下的雪",delegate {app.ShowSnow=!app.ShowSnow;});
            menu.Items.Add(new ToolStripSeparator());
            var labels=new[]{"小号","标准","大号"};
            var factors=new[]{.72,1.0,1.28};
            for(int i=0;i<3;i++){
                int index=i;
                sizes[i]=Item(labels[i],delegate {app.ScaleFactor=factors[index];});
            }
            menu.Opening+=delegate {
                hide.Text=app.Hidden?"显示猫娘":"隐藏猫娘";
                sleep.Text=app.motion.Sleeping?"叫醒她":"打个盹";
                snow.Checked=app.ShowSnow;
                for(int i=0;i<3;i++) sizes[i].Checked=app.ScaleFactor==factors[i];
            };
            menu.Items.Add(new ToolStripSeparator());
            Item("操作说明", delegate {
                MessageBox.Show("打开 Antigravity 的聊天输入框，猫娘会自动出现。\n\n单击跳跃，左右轻抚头顶，拖动换位置。\n右键休息或唤醒，点星星加速追逐。\n\n只在 Antigravity 位于前台时显示。","Snowstar Pet",MessageBoxButtons.OK,MessageBoxIcon.Information);
            });
            Item("退出猫娘",delegate {app.ExitThread();});
            icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            tray=new NotifyIcon{Text="Snowstar · 星雪猫娘",Icon=icon,ContextMenuStrip=menu,Visible=true};
            tray.DoubleClick+=delegate {app.Hidden=!app.Hidden;};
            if(!sidecar)
                tray.ShowBalloonTip(3200,"星雪猫娘已启动","切到 Antigravity 聊天页即可看到她。右键托盘星星可调整大小或退出。",ToolTipIcon.Info);
        }
        private ToolStripMenuItem Item(string label, EventHandler handler) {
            var item=new ToolStripMenuItem(label);
            item.Click+=handler; menu.Items.Add(item);
            return item;
        }
        public void Dispose() {
            if(disposed)return;
            disposed=true; tray.Visible=false; tray.Dispose(); menu.Dispose();
            if(icon!=null)icon.Dispose();
        }
        public static int SelfTest(Companion app) {
            if(app.ShowSnow) return 2;
            foreach(double factor in new[]{.72,1,1.28}) {
                app.ScaleFactor=factor;
                app.Draw(new Rectangle(300,690,700,145),0,1.25,false);
                var mouse=new MouseEventArgs(MouseButtons.Left,1,115,170,0);
                app.Press(null,mouse);app.Release(null,mouse);
                if(app.motion.JumpUntil<=0) return 3;
                app.motion.Sleep(true);
                app.Draw(new Rectangle(310,580,380,255),0,1.25,false);
                if(app.motion.Frame!=Pose.Nap) return 4;
                app.motion.Sleep(false);
            }
            using(var icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath))
                if(icon==null || icon.Width<1) return 5;
            return 0;
        }
    }
}
