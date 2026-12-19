using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32.SafeHandles;

public sealed class WheelState {
    public int[] index = {0,0};
    int held;
    public void Reset(Slot[] slots) {
        for(int i=0;i<2;i++) index[i]=Next(slots,i,-1);
    }
    static int Next(Slot[] slots,int wheel,int current) {
        for(int step=1;step<=4;step++) {
            int pos=(current+step)%4;
            if(slots[4*wheel+pos].Enabled) return pos;
        }
        return -1;
    }
    public Keys Feed(byte[] b,Slot[] slots) {
        if(b.Length!=14 || b[0]!=8 || b[2]!=1) return Keys.None;
        if(b[1]==224 && b[3]==1) {
            int down=b[4]&96;
            for(int w=0;w<2;w++)
                if((down & ~held & (32<<w))!=0) index[w]=Next(slots,w,index[w]);
            held=down;
        }
        if(b[1]==241 && (b[3]==1 || b[3]==2) && (b[5]==1 || b[5]==2)) {
            int w=b[3]-1;
            if(index[w]>=0) {
                Slot s=slots[w*4+index[w]];
                return (Keys)(b[5]==1?s.Right:s.Left);
            }
        }
        return Keys.None;
    }
}

static class Tablet {
    [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid guid);
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern int CM_Get_Device_Interface_List_SizeW(out int size,ref Guid g,string id,int flags);
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern int CM_Get_Device_Interface_ListW(ref Guid g,string id,[Out] char[] buf,int size,int flags);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern SafeFileHandle CreateFile(string path,uint access,uint share,IntPtr sa,uint mode,uint flags,IntPtr template);
    static string Find() {
        Guid g; int n;
        HidD_GetHidGuid(out g);
        if(CM_Get_Device_Interface_List_SizeW(out n,ref g,null,0)!=0) return null;
        char[] buf=new char[n];
        if(CM_Get_Device_Interface_ListW(ref g,null,buf,n,0)!=0) return null;
        return new string(buf).Split((char)0).FirstOrDefault(p=>p.StartsWith(@"\\?\hid#vid_256c&pid_2008&mi_00&col01#",StringComparison.OrdinalIgnoreCase));
    }
    public static void Listen(Action<string> status, Action<byte[]> consume) {
        string previous=null;
        Action<string> show=s=>{if(previous!=s){previous=s;status(s);}};
        while(true) {
            try {
                string path=Find();
                if(path==null) show("Waiting for Kamvas 13 (Gen 3)");
                else using(var handle=CreateFile(path,0x80000000,3,IntPtr.Zero,3,0,IntPtr.Zero)) {
                    if(handle.IsInvalid) throw new IOException();
                    using(var stream=new FileStream(handle,FileAccess.Read,14,false)) {
                        show("Kamvas connected");
                        byte[] b=new byte[14];
                        while(stream.Read(b,0,14)==14) {
                            if(b[0]==8 && (b[1]==224 || b[1]==241)) consume(b);
                        }
                        show("Reconnecting");
                    }
                }
            } catch(IOException){show("Device busy or unplugged. Retrying");}
              catch(UnauthorizedAccessException){show("Cannot read tablet. Retrying");}
            Thread.Sleep(2000);
        }
    }
}

static class Output {
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h,int cmd);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern uint SendInput(uint count,Input[] events,int size);
    [DllImport("user32.dll")] static extern uint MapVirtualKey(uint key,uint type);
    [StructLayout(LayoutKind.Explicit,Size=40)]
    struct Input {
        [FieldOffset(0)] public uint type;
        [FieldOffset(8)] public ushort vk;
        [FieldOffset(10)] public ushort scan;
        [FieldOffset(12)] public uint flags;
    }
    public static bool Valid(Keys chord) {
        int key=(int)(chord&Keys.KeyCode);
        return (chord & ~(Keys.Control|Keys.Shift|Keys.Alt|Keys.KeyCode))==0 &&
            ((key>=48&&key<=57)||(key>=65&&key<=90)||(key>=96&&key<=135)||
             (key>=186&&key<=192)||(key>=219&&key<=223)||(key>=33&&key<=40)||key==32||key==226);
    }
    public static IntPtr Target(string app) {
        IntPtr w=GetForegroundWindow();
        if(w==IntPtr.Zero || GetWindow(w,4)!=IntPtr.Zero) return IntPtr.Zero;
        int pid; GetWindowThreadProcessId(w,out pid);
        try {
            using(var p=Process.GetProcessById(pid)) {
                if(p.ProcessName.Equals(app,StringComparison.OrdinalIgnoreCase) && p.MainWindowHandle==w) return w;
            }
        } catch(ArgumentException){} catch(InvalidOperationException){} catch(System.ComponentModel.Win32Exception){}
        return IntPtr.Zero;
    }
    public static bool Send(IntPtr w,Keys chord) {
        if(!Valid(chord) || w==IntPtr.Zero) return false;
        int vk=(int)(chord&Keys.KeyCode);
        foreach(int k in new[]{1,2,16,17,18,32,91,92,vk}) if(GetAsyncKeyState(k)<0) return true;
        var keys=new System.Collections.Generic.List<int>();
        if((chord&Keys.Control)!=0) keys.Add(17);
        if((chord&Keys.Shift)!=0) keys.Add(16);
        if((chord&Keys.Alt)!=0) keys.Add(18);
        keys.Add(vk);
        var data=new Input[keys.Count*2];
        for(int i=0;i<keys.Count;i++) {
            int k=keys[i];
            Input input=new Input{type=1,vk=(ushort)k,scan=(ushort)MapVirtualKey((uint)k,0),flags=(uint)((k>=33&&k<=40)||k==111?1:0)};
            data[i]=input;input.flags|=2;data[data.Length-1-i]=input;
        }
        if(GetForegroundWindow()!=w) return true;
        return SendInput((uint)data.Length,data,40)==data.Length;
    }
}
