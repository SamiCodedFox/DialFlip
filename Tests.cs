using System;
using System.IO;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using System.Linq;
class Tests {
    static void Check(bool pass){if(!pass)throw new Exception("Test failed");}
    [STAThread] static void Main(string[] args) {
        if(args.Contains("--device")) {
            var ev=new ManualResetEvent(false);
            new Thread(()=>Tablet.Listen(s=>{Console.WriteLine(s);ev.Set();},b=>{})){IsBackground=true}.Start();
            Check(ev.WaitOne(5000));Thread.Sleep(1000);return;
        }
        var slots=Slot.Defaults(false);var d=new WheelState();
        Slot.Validate(slots);
        Check(slots.Where(s=>s.Enabled).Select(s=>s.Name).SequenceEqual(
            new[]{"Rotate view","Zoom","Brush size","Opacity"}));
        d.Reset(slots);
        foreach(int w in new[]{0,1}) {
            byte[] press=new byte[14];press[0]=8;press[1]=224;press[2]=press[3]=1;
            foreach(int expected in new[]{1,0}) {
                press[4]=(byte)(32<<w);d.Feed(press,slots);
                Check(d.index[w]==expected && d.index[1-w]==0);
                press[4]=0;d.Feed(press,slots);
            }
        }
        foreach(int i in new[]{2,3,6,7}) {
            Check(!slots[i].Enabled && slots[i].Left==0 && slots[i].Right==0);
            slots[i]=new Slot("Custom "+i,(Keys)((int)Keys.F1+i),(Keys)((int)Keys.F2+i),true);
        }
        Slot.Validate(slots);
        d.Reset(slots);
        for(int w=0;w<2;w++) {
            byte[] click=new byte[14];click[0]=8;click[1]=224;click[2]=click[3]=1;click[4]=(byte)(32<<w);
            byte[] turn=new byte[14];turn[0]=8;turn[1]=241;turn[2]=1;turn[3]=(byte)(1+w);
            for(int i=0;i<4;i++) {
                Check(d.index[w]==i && d.index[1-w]==0);
                turn[5]=1;Check((int)d.Feed(turn,slots)==slots[4*w+i].Right);
                turn[5]=2;Check((int)d.Feed(turn,slots)==slots[4*w+i].Left);
                d.Feed(click,slots);d.Feed(click,slots);
                var up=(byte[])click.Clone();up[4]=0;d.Feed(up,slots);
            }
            Check(d.index[w]==0);
        }
        slots[0].Enabled=slots[2].Enabled=false;d.Reset(slots);Check(d.index[0]==1);
        foreach(var s in slots)s.Enabled=false;
        d.Reset(slots);Check(d.index[0]==-1 && d.index[1]==-1);
        Check(d.Feed(new byte[2],slots)==Keys.None);
        string file=Path.GetTempFileName();
        try {
            Slot.Save(file,Slot.Defaults(false));Check(Slot.Load(file)[0].Right==222);
            Slot.Save(file,Slot.Defaults(true));Check(Slot.Load(file)[0].Name=="Zoom");
            File.WriteAllText(file,"<not-a-profile/>");
            bool invalid=false;try{Slot.Load(file);}catch(InvalidOperationException){invalid=true;} Check(invalid);
        }finally{File.Delete(file);}
        Application.EnableVisualStyles();
        using(var f=new Editor(true)) {
            f.StartPosition=FormStartPosition.Manual;
            f.Location=new Point(-10000,-10000);f.ShowInTaskbar=false;
            f.Show();Application.DoEvents();
            using(var bmp=new Bitmap(f.Width,f.Height)){
                f.DrawToBitmap(bmp,new Rectangle(0,0,f.Width,f.Height));
                if(args.Contains("--layout"))bmp.Save("layout.png");
            }
            var btn=f.Controls.OfType<Button>().First();
            var keyButton=f.Controls.OfType<Button>().First(b=>b.Tag is Keys);
            keyButton.PerformClick();
            var method=typeof(Editor).GetMethod("ProcessCmdKey",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
            method.Invoke(f,new object[]{new Message(),Keys.Control|Keys.F6});
            Check((Keys)keyButton.Tag==(Keys.Control|Keys.F6));
            Console.WriteLine("Width "+f.ClientSize.Width+" height "+f.ClientSize.Height+" first button "+btn.Bounds);
        }
        Console.WriteLine("Mode, direction, release, skip, XML and form checks passed.");
    }
}
