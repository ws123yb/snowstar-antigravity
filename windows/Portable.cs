using System;
using System.Drawing;
using System.Windows.Forms;
using System.Reflection;
using System.IO;
using System.Collections.Generic;

[assembly: AssemblyTitle("Snowstar Pet")]
[assembly: AssemblyProduct("Snowstar Pet for Antigravity")]
[assembly: AssemblyVersion("3.0.3.0")]

namespace Snowstar {
    internal sealed class Portable : IDisposable {
        private readonly Companion app;
        private readonly NotifyIcon tray;
        private readonly ContextMenuStrip menu=new ContextMenuStrip();
        private readonly Icon icon;
        private readonly List<ToolStripMenuItem> pets=new List<ToolStripMenuItem>();
        private readonly List<string> files=new List<string>();
        private static readonly string Home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Snowstar");
        private static readonly string Settings=Path.Combine(Home,"preferences-v3.txt");
        private int current;
        private bool disposed;

        private ToolStripMenuItem Item(string title,EventHandler handler) {
            var item=new ToolStripMenuItem(title);
            menu.Items.Add(item); item.Click+=handler;
            return item;
        }
        void Choose(int n) {
            app.Select(n<Atlas.Images.Length?n:-1,files[n]);
            current=n;
            for(int i=0;i<pets.Count;i++) pets[i].Checked=n==i;
        }
        void AddPet(string label,string file) {
            int n=pets.Count;
            var item=new ToolStripMenuItem(label.Replace("&","&&"));
            item.Click+=async delegate {
                try {
                    if(n>0 && n<Atlas.Images.Length && !Atlas.Verified(n,Atlas.FileFor(n))){
                        if(MessageBox.Show("从 GitHub 的 yfcyy889-ops/codex-ai-anime-girl-pets 获取「"+label+"」？约 2.5 MB，校验后保存在本机。仅请求角色包，不发送聊天数据。","Snowstar",MessageBoxButtons.OKCancel,MessageBoxIcon.Information)!=DialogResult.OK)return;
                        item.Enabled=false;
                        await System.Threading.Tasks.Task.Run(()=>Atlas.Fetch(n));
                        if(disposed)return;
                        item.Enabled=true;
                    }
                    Choose(n);Save();
                }catch(Exception e){if(!disposed){item.Enabled=true;Problem(e);}}
            };
            menu.Items.Insert(n,item);pets.Add(item);files.Add(file);
        }
        void Save(){
            try{
                Directory.CreateDirectory(Home);
                File.WriteAllLines(Settings,new[]{current.ToString(),((int)Math.Round(app.ScaleFactor*100)).ToString(),
                    ((int)Math.Round(app.motion.Speed*100)).ToString(),app.ShowSnow.ToString(),app.motion.Quiet.ToString(),files[current]??""});
            }catch(IOException){}catch(UnauthorizedAccessException){}
        }
        void Restore(){
            for(int i=0;i<Atlas.Builtins.Length;i++) AddPet(Atlas.Builtins[i],null);
            try {
                var dir=Path.Combine(Home,"Pets");
                if(Directory.Exists(dir))foreach(string file in Directory.GetFiles(dir)) if(file.EndsWith(".png")||file.EndsWith(".gif"))AddPet(Path.GetFileNameWithoutExtension(file),file);
                if(File.Exists(Settings)) {
                    string[] lines=File.ReadAllLines(Settings);
                    if(lines.Length>=6){
                        app.ScaleFactor=Math.Max(.6,Math.Min(1.4,int.Parse(lines[1])*.01));
                        app.motion.Speed=Math.Max(.4,Math.Min(1.6,int.Parse(lines[2])*.01));
                        app.ShowSnow=lines[3]=="True";app.motion.Quiet=lines[4]=="True";
                        int n=lines[5].Length>0?files.IndexOf(lines[5]):int.Parse(lines[0]);
                        if(n>=0 && n<files.Count){Choose(n);return;}
                    }
                }
            }catch(Exception){}
            Choose(0);
        }
        void Problem(Exception e) {
            MessageBox.Show("无法载入角色。若系统没有 WebP 解码器，请安装 Microsoft WebP 图像扩展或选择 PNG。\n"+e.Message,"Snowstar",MessageBoxButtons.OK,MessageBoxIcon.Information);
        }
        void Import(){
            using(var dialog=new OpenFileDialog{Filter=Atlas.Supported,Title="导入透明图集 · 8 列 × 9 或 11 行"}) {
                if(dialog.ShowDialog()!=DialogResult.OK)return;
                try{
                    string dir=Path.Combine(Home,"Pets");
                    Directory.CreateDirectory(dir);
                    string name=Path.GetFileNameWithoutExtension(dialog.FileName);
                    if(name.Length>42)name=name.Substring(0,42);
                    bool gif=dialog.FileName.EndsWith(".gif",StringComparison.OrdinalIgnoreCase);
                    string ext=gif?".gif":".png";
                    string dest=Path.Combine(dir,name+ext);
                    for(int n=2;File.Exists(dest);n++)dest=Path.Combine(dir,name+" "+n+ext);
                    using(var pack=Atlas.Load(dialog.FileName))
                    if(gif)File.Copy(dialog.FileName,dest);else using(var file=File.Open(dest,FileMode.CreateNew,FileAccess.Write))pack.Sheet.Save(file,System.Drawing.Imaging.ImageFormat.Png);
                    AddPet(Path.GetFileNameWithoutExtension(dest),dest);
                    Choose(pets.Count-1); Save();
                }catch(Exception e){Problem(e);}
            }
        }
        void Slider(string title,int low,int high,int value,Action<int> update) {
            var caption=new ToolStripMenuItem(title+"   "+value+"%"){Enabled=false};
            menu.Items.Add(caption);
            var slider=new TrackBar{Minimum=low,Maximum=high,SmallChange=5,LargeChange=10,
                TickStyle=TickStyle.None,AutoSize=false,Height=28,Width=190,Value=value,AccessibleName=title};
            slider.ValueChanged+=delegate {caption.Text=title+"   "+slider.Value+"%";update(slider.Value);};
            menu.Items.Add(new ToolStripControlHost(slider));
        }
        public Portable(Companion companion,bool sidecar) {
            app=companion;
            Restore();
            menu.Items.Add(new ToolStripSeparator());
            Item("导入本地角色…",delegate {Import();});
            var quiet=Item("安静阅读",delegate {app.motion.Quiet=!app.motion.Quiet;app.motion.Sleep(false);});
            var hide=Item("隐藏伙伴",delegate {app.Hidden=!app.Hidden;});
            var snow=Item("脚下薄雪",delegate {app.ShowSnow=!app.ShowSnow;});
            menu.Items.Add(new ToolStripSeparator());
            Slider("角色大小",60,140,(int)Math.Round(app.ScaleFactor*100),delegate(int value){app.ScaleFactor=value*.01;});
            Slider("行走速度",40,160,(int)Math.Round(app.motion.Speed*100),delegate(int value){app.motion.Speed=value*.01;});
            menu.Opening+=delegate {
                hide.Text=app.Hidden?"显示伙伴":"隐藏伙伴";
                quiet.Checked=app.motion.Quiet;snow.Checked=app.ShowSnow;
            };
            menu.Closed+=delegate {Save();};
            menu.Items.Add(new ToolStripSeparator());
            Item("操作说明", delegate {
                MessageBox.Show("在 Antigravity 聊天窗口中，单击伙伴跳跃，轻扫头顶、拖动换位置，右键打盹。\n\n点模型旁的「思考强度」，或右键点伙伴身旁的小星星。窗口较窄时按钮在输入框右上方。拖动圆钮或点刻度即可。读取菜单时鼠标会短暂移动并返回。\n\n可导入 GIF 或 8 列 9 行或 11 行的透明图集，单帧比例 192 × 208。","Snowstar",MessageBoxButtons.OK,MessageBoxIcon.Information);
            });
            Item("退出 Snowstar",delegate {app.ExitThread();});
            icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            tray=new NotifyIcon{Text="Snowstar · 右键切换伙伴",Icon=icon,ContextMenuStrip=menu,Visible=true};
            tray.DoubleClick+=delegate {app.Hidden=!app.Hidden;};
            if(!sidecar)tray.ShowBalloonTip(2600,"Snowstar 已启动","在聊天框点「思考强度」调档，右键托盘星星切换伙伴。",ToolTipIcon.Info);
        }
        public void Dispose(){
            if(disposed)return;
            disposed=true;tray.Visible=false;tray.Dispose();menu.Dispose();
            if(icon!=null)icon.Dispose();
        }
        public static int SelfTest(Companion app) {
            if(app.ShowSnow) return 2;
            for(int n=0;n<Atlas.Images.Length;n++) {
                if(n>0 && !Atlas.Verified(n,Atlas.FileFor(n)))continue;
                app.Select(n,null);
                app.Draw(new Rectangle(300,690,700,145),0,1.25,false);
            }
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
