using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
class DialIcon {
    static void Main() {
        using(var bmp=new Bitmap(64,64))
        using(var g=Graphics.FromImage(bmp))
        using(var ring=new Pen(Color.FromArgb(65,226,205),6))
        using(var tick=new Pen(Color.White,6)) {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.FillEllipse(new SolidBrush(Color.FromArgb(24,37,60)),1,1,62,62);
            ring.StartCap=ring.EndCap=tick.StartCap=tick.EndCap=LineCap.Round;
            g.DrawArc(ring,11,11,42,42,-30,285);
            g.DrawLine(tick,32,32,46,14);
            g.FillEllipse(Brushes.White,26,26,12,12);
            using(var icon=Icon.FromHandle(bmp.GetHicon()))
            using(var file=File.Create("DialFlip.ico"))icon.Save(file);
        }
    }
}
