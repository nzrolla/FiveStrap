using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
class Logo{
[STAThread]static void Main(){
var data=new MemoryStream();var w=new BinaryWriter(data);
int[] sizes={16,24,32,48,64,128,256};
w.Write((ushort)0);w.Write((ushort)1);w.Write((ushort)sizes.Length);
int pos=6+16*sizes.Length;
foreach(int n in sizes){
var v=new DrawingVisual();
using(var d=v.RenderOpen()){
RenderOptions.SetBitmapScalingMode(v,BitmapScalingMode.HighQuality);
var img=new BitmapImage();img.BeginInit();img.UriSource=new Uri(Path.GetFullPath("Five.png"));img.DecodePixelWidth=n;img.CacheOption=BitmapCacheOption.OnLoad;img.EndInit();
d.DrawImage(img,new Rect(0,0,n,n));
}
var b=new RenderTargetBitmap(n,n,96,96,PixelFormats.Pbgra32);b.Render(v);
var e=new PngBitmapEncoder();e.Frames.Add(BitmapFrame.Create(b));var ms=new MemoryStream();e.Save(ms);var png=ms.ToArray();
w.Write((byte)n);w.Write((byte)n);w.Write((ushort)0);w.Write((ushort)1);w.Write((ushort)32);w.Write(png.Length);w.Write(pos);
long p=data.Position;data.Position=pos;w.Write(png);pos+=png.Length;data.Position=p;
}
File.WriteAllBytes("FiveStrap.ico",data.ToArray());
}}


