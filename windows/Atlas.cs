using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using Wpf=System.Windows.Media.Imaging;
using System.Linq;

namespace Snowstar {
    // An atlas is data only. Never extract user archives or run their contents.
    internal sealed class Atlas : IDisposable {
        internal readonly Bitmap Sheet;
        readonly int rows;
        internal const int MaxBytes=24*1024*1024;
        internal const string Supported="角色图集或压缩包|*.zip;*.webp;*.png;*.gif";
        internal static readonly string[] Builtins={"星雪 · 猫娘","DeepSeek · 鲸鱼娘","Claude · 大小姐","ChatGPT · 白龙娘"};
        internal static readonly string[] Images={"","deepseek","claude","gpt"};
        static readonly string[] Urls={"",
            "https://raw.githubusercontent.com/yfcyy889-ops/codex-ai-anime-girl-pets/0b8f2dc035d9645684dcb291888a21d53920a36d/DeepSeek%E5%A8%98/deepseek-maiden-v2-upload.zip",
            "https://raw.githubusercontent.com/yfcyy889-ops/codex-ai-anime-girl-pets/0b8f2dc035d9645684dcb291888a21d53920a36d/Claude%E5%A8%98/claude-maiden-v2-upload.zip",
            "https://raw.githubusercontent.com/yfcyy889-ops/codex-ai-anime-girl-pets/0b8f2dc035d9645684dcb291888a21d53920a36d/GPT%E9%BE%99%E5%A8%98/gpt-dragon-girl-v2-upload.zip"};
        static readonly string[] Hashes={"",
            "4b5245d1caad984a87f5fbb3bbad3af7311cbd60b0cc55c8da0188b96a867292",
            "be46b0aa6947e8ec299cb8fcce48aa33f9c4dacd9ef4280bb5c203c52b839f44",
            "27c10e607655cc9af09985f1d9030555e4be68dd781a269176574a80cbe08a63"};
        internal static readonly string Cache=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Snowstar","Packs");

        internal static string FileFor(int index) {
            string filename=Images[index]+".zip";
            string beside=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Packs",filename);
            return Verified(index,beside)?beside:Path.Combine(Cache,filename);
        }
        internal static bool Verified(int index,string path) {
            if(!File.Exists(path) || new FileInfo(path).Length>MaxBytes)return false;
            using(var stream=File.OpenRead(path))
            using(var hash=System.Security.Cryptography.SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(stream)).Replace("-","").ToLowerInvariant()==Hashes[index];
        }
        internal static void Fetch(int index,string destination=null){
            string cache=destination??Cache;
            Directory.CreateDirectory(cache);
            System.Net.ServicePointManager.SecurityProtocol|=(System.Net.SecurityProtocolType)3072;
            string temp=Path.Combine(cache,Guid.NewGuid().ToString("N")+".tmp");
            string target=Path.Combine(cache,Images[index]+".zip");
            try{
                var request=(System.Net.HttpWebRequest)System.Net.WebRequest.Create(Urls[index]);
                request.AllowAutoRedirect=false;request.Timeout=20000;request.ReadWriteTimeout=15000;
                using(var response=request.GetResponse())
                using(var input=response.GetResponseStream())
                using(var output=File.Open(temp,FileMode.CreateNew,FileAccess.Write)){
                    byte[] buf=new byte[65536];int n;
                    while((n=input.Read(buf,0,buf.Length))>0) {
                        if(output.Length+n>MaxBytes)throw new InvalidDataException("角色包过大。");
                        output.Write(buf,0,n);
                    }
                }
                if(!Verified(index,temp))throw new InvalidDataException("资源版本不符，已停止加载。");
                if(File.Exists(target))File.Replace(temp,target,null);else File.Move(temp,target);
            } finally {if(File.Exists(temp))File.Delete(temp);}
        }

        readonly MemoryStream gifData;
        int[] ends;
        int previous=-1;
        internal Atlas(Bitmap sheet,MemoryStream data=null) {
            Sheet=sheet;gifData=data;
            if(data!=null){
                if(sheet.Width>1500 || sheet.Height>1500)throw new InvalidDataException("GIF 尺寸过大。");
                var dimension=System.Drawing.Imaging.FrameDimension.Time;
                int count=sheet.GetFrameCount(dimension);
                if(count>600)throw new InvalidDataException("GIF 最多 600 帧。");
                byte[] delays=sheet.PropertyIdList.Contains(0x5100)?sheet.GetPropertyItem(0x5100).Value:new byte[0];
                ends=new int[count];
                for(int i=0;i<count;i++){
                    int delay=delays.Length>=4*i+4?BitConverter.ToInt32(delays,i*4):10;
                    ends[i]=(i>0?ends[i-1]:0)+Math.Min(6000,Math.Max(1,delay));
                }
                return;
            }
            rows=(int)Math.Round(8.0*sheet.Height/sheet.Width*192/208);
            if(sheet.Width%8!=0 || (rows!=9 && rows!=11) || sheet.Height%rows!=0 ||
                sheet.Width/8*208!=sheet.Height/rows*192) {
                sheet.Dispose();
                throw new InvalidDataException("需要 8 列、9 或 11 行的透明图集，单帧比例 192 × 208。");
            }
        }
        public void Dispose(){Sheet.Dispose();if(gifData!=null)gifData.Dispose();}
        static Bitmap Decode(Stream stream) {
            var decoder=Wpf.BitmapDecoder.Create(stream,System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat,Wpf.BitmapCacheOption.None);
            var frame=decoder.Frames[0];
            int w=frame.PixelWidth,h=frame.PixelHeight;
            if(w<96 || h<96 || w>4096 || h>4608 || (long)w*h>12000000)
                throw new InvalidDataException("图集尺寸不支持。建议使用 1536 × 1872 或 1536 × 2288。");
            var fmt=new Wpf.FormatConvertedBitmap(frame,System.Windows.Media.PixelFormats.Pbgra32,null,0);
            var bmp=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
            var bits=bmp.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,bmp.PixelFormat);
            try{fmt.CopyPixels(System.Windows.Int32Rect.Empty,bits.Scan0,h*bits.Stride,bits.Stride);}
            catch{bmp.UnlockBits(bits);bmp.Dispose();throw;}
            bmp.UnlockBits(bits);
            return bmp;
        }
        internal static Atlas Load(string path) {
            using(var stream=File.OpenRead(path)){
                if(stream.Length>MaxBytes || stream.Length<16)throw new InvalidDataException("图集或 ZIP 最大 24 MB。");
                if(path.EndsWith(".gif",StringComparison.OrdinalIgnoreCase)){
                    var memory=new MemoryStream(File.ReadAllBytes(path));
                    return new Atlas(new Bitmap(memory),memory);
                }
                if(!path.EndsWith(".zip",StringComparison.OrdinalIgnoreCase))return new Atlas(Decode(stream));
                using(var archive=new ZipArchive(stream,ZipArchiveMode.Read)){
                    var entries=archive.Entries.Where(e=>e.FullName.IndexOf("__MACOSX",StringComparison.OrdinalIgnoreCase)<0 &&
                        (e.Name.Equals("spritesheet.webp",StringComparison.OrdinalIgnoreCase)||e.Name.Equals("spritesheet.png",StringComparison.OrdinalIgnoreCase))).Take(2).ToArray();
                    if(entries.Length!=1 || entries[0].Length>MaxBytes)
                        throw new InvalidDataException("请选单个角色包，内含一张 spritesheet.webp 或 spritesheet.png。");
                    using(var data=new MemoryStream())
                    using(var input=entries[0].Open()){
                        var buffer=new byte[65536];int n;
                        while((n=input.Read(buffer,0,buffer.Length))>0){
                            if(data.Length+n>MaxBytes)throw new InvalidDataException("图集过大。");
                            data.Write(buffer,0,n);
                        }
                        data.Position=0;return new Atlas(Decode(data));
                    }
                }
            }
        }
        // Rows 0..8: idle, right, left, wave, jump, failed, waiting, running, review.
        static readonly int[] lengths={7,8,8,4,5,8,6,6,6};
        internal Rectangle Source(Motion m,double time,out bool flip) {
            int pose=(int)m.Frame, row=0,col=0;
            bool walk=pose<4,run=pose>=6 && pose<=9;
            flip=m.Direction<0;
            if(ends!=null) {
                int elapsed=(int)(time*100%ends[ends.Length-1]);
                int frame=Array.FindIndex(ends,t=>elapsed<t);
                if(frame!=previous)Sheet.SelectActiveFrame(FrameDimension.Time,frame);
                previous=frame;
                return new Rectangle(0,0,Sheet.Width,Sheet.Height);
            }
            flip=false;
            if(walk || run)row=m.Direction>0?1:2;
            else if(m.Frame==Pose.Jump)row=4;
            else if(m.Frame==Pose.Happy)row=3;
            else if(m.Frame==Pose.Read)row=7;
            else if(m.Frame==Pose.Nap)row=6;
            if(row==0 && rows==11 && m.HoverUntil>time){
                row=9+m.Look/8;col=m.Look%8;
            }else{
                col=(int)(time*(run?15:walk?10*m.Speed:6))%lengths[row];
                while(col>0 && Empty(col,row))col--;
            }
            int w=Sheet.Width/8,h=Sheet.Height/rows;
            return new Rectangle(col*w,row*h,w,h);
        }
        internal float Ground {get{return ends==null?202f/208:1f;}}
        readonly int[,] visible=new int[9,8];
        bool Empty(int c,int r) {
            if(visible[r,c]==0){
                int w=Sheet.Width/8,h=Sheet.Height/rows;
                visible[r,c]=-1;
                for(int y=h/8;y<h && visible[r,c]<0;y+=Math.Max(1,h/12))
                    for(int x=w/8;x<w;x+=Math.Max(1,w/12))
                        if(Sheet.GetPixel(w*c+x,h*r+y).A>30){visible[r,c]=1;break;}
            }
            return visible[r,c]<0;
        }
    }
}
