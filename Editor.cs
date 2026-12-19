using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Drawing;
using System.Windows.Forms;
using System.Xml;
using System.Xml.Serialization;

public class Slot {
    public bool Enabled;
    public string Name;
    public int Left,Right;
    public Slot(){}
    public Slot(string name,Keys a,Keys b,bool on) {
        Enabled=on; Name=name; Left=(int)a; Right=(int)b;
    }
    public static Slot[] Defaults(bool ps) {
        var rotation=new Slot("Rotate view",Keys.OemMinus,Keys.OemQuotes,true);
        var zoom=new Slot("Zoom",Keys.Control|Keys.Subtract,Keys.Control|Keys.Add,true);
        var size=new Slot("Brush size",Keys.OemOpenBrackets,Keys.OemCloseBrackets,true);
        var opacity=new Slot("Opacity",Keys.Control|Keys.OemOpenBrackets,Keys.Control|Keys.OemCloseBrackets,true);
        if(ps) return new[]{zoom,new Slot(),new Slot(),new Slot(),size,new Slot(),new Slot(),new Slot()};
        return new[]{rotation,zoom,new Slot(),new Slot(),
                     size,opacity,new Slot(),new Slot()};
    }
    public static void Validate(Slot[] slots) {
        if(slots==null || slots.Length!=8) throw new InvalidDataException("Expected eight slots.");
        for(int i=0;i<8;i++) {
            Slot s=slots[i];
            if(s==null || (s.Name??"").Length>24 ||
               (s.Enabled && (String.IsNullOrWhiteSpace(s.Name)||s.Left==0||s.Right==0)) ||
               (s.Left!=0&&!Output.Valid((Keys)s.Left)) || (s.Right!=0&&!Output.Valid((Keys)s.Right)))
                throw new InvalidDataException((i<4?"Top":"Bottom")+" slot "+(i%4+1)+" needs a name and two valid shortcuts, or turn it off.");
        }
    }
    public static Slot[] Load(string file) {
        using(var reader=XmlReader.Create(file,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,MaxCharactersInDocument=32768,XmlResolver=null})) {
            var slots=(Slot[])new XmlSerializer(typeof(Slot[])).Deserialize(reader);
            Validate(slots);return slots;
        }
    }
    public static void Save(string file,Slot[] slots) {
        Validate(slots);
        string tmp=file+"."+Guid.NewGuid()+".tmp";
        try {
            using(var writer=File.Create(tmp)) new XmlSerializer(typeof(Slot[])).Serialize(writer,slots);
            if(File.Exists(file)) File.Replace(tmp,file,null); else File.Move(tmp,file);
        } finally {if(File.Exists(tmp)) File.Delete(tmp);}
    }
}

class Editor : Form {
    readonly CheckBox[] enabled=new CheckBox[8];
    readonly TextBox[] names=new TextBox[8];
    readonly Button[] shortcuts=new Button[16];
    readonly ComboBox apps=new ComboBox();
    readonly Label status=new Label(), hint=new Label();
    readonly CheckBox active=new CheckBox();
    readonly NotifyIcon tray=new NotifyIcon();
    readonly object gate=new object();
    readonly WheelState[] wheels={new WheelState(),new WheelState()};
    readonly Slot[][] profiles=new Slot[2][];
    readonly string[] targets={"CLIPStudioPaint","Photoshop"};
    readonly string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DialFlip");
    readonly Color ink=Color.FromArgb(29,38,62), teal=Color.FromArgb(0,110,104);
    volatile bool closing, paused;
    bool dirty,loading;
    int selected=0,capture=-1;
    string device="Connecting";
    string FileFor(int i){return Path.Combine(dir,targets[i]+".xml");}
    Label TextAt(string text,int x,int y,int width,int height,float size,bool bold) {
        var l=new Label{Text=text,Bounds=new Rectangle(x,y,width,height),TextAlign=ContentAlignment.MiddleLeft,
            Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular)};
        Controls.Add(l);return l;
    }
    Button Btn(string text,int x,int y,int width,Action click) {
        Button b=new Button{Text=text,Bounds=new Rectangle(x,y,width,32),FlatStyle=FlatStyle.Flat,BackColor=Color.White};
        b.FlatAppearance.BorderColor=Color.FromArgb(202,211,225);
        b.Click+=(o,e)=>{CancelCapture();click();}; Controls.Add(b);return b;
    }
    static string Caption(Keys k) {
        if(k==Keys.None)return "+ Set shortcut";
        if(k==Keys.OemQuotes)return "Apostrophe  (')";
        if(k==Keys.OemMinus)return "Minus  (-)";
        string v=new KeysConverter().ConvertToInvariantString(k);
        return v.Replace("OemMinus","-").Replace("Oem7","'").Replace("OemQuotes","'").Replace("Oem4","[").Replace("OemOpenBrackets","[").Replace("Oem6","]").Replace("OemCloseBrackets","]").Replace("Subtract","Num -").Replace("Add","Num +");
    }
    void SetKey(int i,Keys k){
        shortcuts[i].Tag=k;shortcuts[i].Text=Caption(k);
        shortcuts[i].ForeColor=k==Keys.None?Color.SlateGray:ink;
    }
    void CancelCapture() {
        if(capture<0)return;
        Button b=shortcuts[capture]; b.BackColor=Color.White;b.Text=Caption((Keys)b.Tag);capture=-1;
    }
    protected override bool ProcessCmdKey(ref Message msg, Keys key) {
        if(capture<0)return base.ProcessCmdKey(ref msg,key);
        if(key==Keys.Escape) CancelCapture();
        else if(Output.Valid(key)) {
            int i=capture;CancelCapture();SetKey(i,key);dirty=true;
        }
        return true;
    }
    void Fill(Slot[] slots,bool on) {
        loading=true;CancelCapture(); active.Checked=on;
        for(int i=0;i<8;i++) {
            enabled[i].Checked=slots[i].Enabled;names[i].Text=slots[i].Name??"";
            SetKey(i*2,(Keys)slots[i].Left);SetKey(i*2+1,(Keys)slots[i].Right);
        }
        loading=false;dirty=false;
    }
    Slot[] Read() {
        var s=new Slot[8];
        for(int i=0;i<8;i++)s[i]=new Slot(names[i].Text.Trim(),(Keys)shortcuts[i*2].Tag,(Keys)shortcuts[i*2+1].Tag,enabled[i].Checked);
        Slot.Validate(s);return s;
    }
    void Warn(Exception ex){MessageBox.Show(this,ex.Message,"DialFlip",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    void Save() {
        try {
            Slot[] s=Read();
            Directory.CreateDirectory(dir);
            Slot.Save(FileFor(selected),s);
            File.WriteAllText(FileFor(selected)+".state",active.Checked?"on":"off");
            lock(gate) {profiles[selected]=active.Checked?s:null;wheels[selected].Reset(s);}
            dirty=false;hint.Text="Saved. Both wheels start at their first checked slot.";
        } catch(Exception ex){Warn(ex);}
    }
    void LoadProfile(int p) {
        Slot[] s=Slot.Defaults(p==1);
        bool on=false;
        try {
            if(File.Exists(FileFor(p))) {
                s=Slot.Load(FileFor(p));
                on=File.Exists(FileFor(p)+".state") && File.ReadAllText(FileFor(p)+".state")=="on";
            }
        } catch(Exception ex){Warn(ex);}
        lock(gate){profiles[p]=on?s:null;wheels[p].Reset(s);}
        if(selected==p) Fill(s,on);
    }
    void Share(bool export) {
        using(FileDialog dlg=export?(FileDialog)new SaveFileDialog():new OpenFileDialog()) {
            dlg.Filter="DialFlip profile (*.xml)|*.xml";dlg.FileName=targets[selected]+"-dials.xml";
            if(dlg.ShowDialog(this)!=DialogResult.OK)return;
            try {
                if(export) Slot.Save(dlg.FileName,Read());
                else {Fill(Slot.Load(dlg.FileName),false);dirty=true;hint.Text="Review imported keys, then enable the profile and save.";}
            }catch(Exception ex){Warn(ex);}
        }
    }
    bool Discard(){return !dirty || MessageBox.Show(this,"Discard unsaved edits?","DialFlip",MessageBoxButtons.YesNo)==DialogResult.Yes;}
    void Restore(){Show();WindowState=FormWindowState.Normal;Activate();}
    void UI(Action a){if(!closing && IsHandleCreated)try{BeginInvoke(a);}catch(InvalidOperationException){}}
    void HandleReport(byte[] b) {
        if(paused||closing)return;
        lock(gate) {
            for(int i=0;i<2;i++) {
                Slot[] s=profiles[i];if(s==null)continue;
                IntPtr w=Output.Target(targets[i]);if(w==IntPtr.Zero)continue;
                Keys key=wheels[i].Feed(b,s);
                if(key!=Keys.None && !Output.Send(w,key))UI(()=>hint.Text="Shortcut blocked. Check that both apps run as a normal user.");
                if(b[1]==224) {
                    string[] modes={ "Off","Off" };
                    for(int j=0;j<2;j++)if(wheels[i].index[j]>=0)modes[j]=s[4*j+wheels[i].index[j]].Name;
                    string text="Top: "+modes[0]+" / Bottom: "+modes[1];
                    UI(()=>tray.Text=text.Substring(0,Math.Min(63,text.Length)));
                }
                return;
            }
        }
    }
    public Editor(bool preview) {
        SuspendLayout();
        Text="DialFlip   /   0.1.1 beta";Font=new Font("Segoe UI",10);ForeColor=ink;BackColor=Color.FromArgb(244,247,251);
        ClientSize=new Size(710,644);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
        StartPosition=FormStartPosition.CenterScreen; AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
        TextAt("DialFlip",24,11,195,43,21,true).ForeColor=teal;
        status.Bounds=new Rectangle(240,19,442,28);status.TextAlign=ContentAlignment.MiddleRight;Controls.Add(status);
        TextAt("Turn off Enable Dial in Huion for this app. Click a wheel center to cycle checked modes.",25,56,665,28,10,false);
        apps.DropDownStyle=ComboBoxStyle.DropDownList;apps.Items.AddRange(new object[]{"Clip Studio Paint","Photoshop"});
        apps.Bounds=new Rectangle(27,97,204,32);apps.SelectedIndex=0;Controls.Add(apps);
        active.Text="Enable this profile";active.Bounds=new Rectangle(248,94,196,30);Controls.Add(active);
        active.CheckedChanged+=(o,e)=>{if(!loading)dirty=true;};
        Btn("Import",468,93,102,()=>{if(Discard())Share(false);});
        Btn("Export",580,93,102,()=>Share(true));
        for(int w=0;w<2;w++) {
            int y=138+197*w;
            TextAt(w==0?"TOP WHEEL":"BOTTOM WHEEL",25,y,143,26,10,true).ForeColor=teal;
            TextAt("Mode name",179,y,130,26,9,true);
            TextAt("Counterclockwise",322,y,174,26,9,true);TextAt("Clockwise",509,y,170,26,9,true);
            for(int pos=0;pos<4;pos++) {
                int i=4*w+pos, row=y+30+39*pos;
                enabled[i]=new CheckBox{Text=(pos+1).ToString(),Bounds=new Rectangle(28,row,49,31)};
                enabled[i].CheckedChanged+=(o,e)=>{if(!loading)dirty=true;};Controls.Add(enabled[i]);
                names[i]=new TextBox{Bounds=new Rectangle(82,row+3,223,28),MaxLength=24,AccessibleName="Mode name "+(i+1)};
                names[i].TextChanged+=(o,e)=>{if(!loading)dirty=true;};Controls.Add(names[i]);
                for(int d=0;d<2;d++) {
                    int k=i*2+d;
                    shortcuts[k]=Btn("",320+187*d,row,175,()=>{capture=k;shortcuts[k].BackColor=Color.PaleTurquoise;shortcuts[k].Text="Press keys...";});
                    shortcuts[k].Leave+=(o,e)=>CancelCapture();
                }
            }
        }
        hint.Bounds=new Rectangle(26,534,660,38);hint.Text="To add a mode, name a blank row, set both shortcuts and check its box. Save changes.";Controls.Add(hint);
        Btn("Load defaults",26,586,141,()=>{if(Discard()){Fill(Slot.Defaults(selected==1),false);dirty=true;}});
        Btn("Minimize to tray",340,586,161,()=>{if(!dirty)Hide();else hint.Text="Save changes before hiding the window.";});
        var save=Btn("Save changes",513,586,169,Save);save.Enabled=!preview;save.BackColor=teal;save.ForeColor=Color.White;
        apps.SelectedIndexChanged+=(o,e)=>{
            if(apps.SelectedIndex==selected)return;
            if(!Discard()){apps.SelectedIndex=selected;return;}
            selected=apps.SelectedIndex;LoadProfile(selected);
        };
        Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);tray.Icon=Icon;tray.Text="DialFlip";tray.DoubleClick+=(o,e)=>Restore();
        var menu=new ContextMenuStrip();menu.Items.Add("Settings",null,(o,e)=>Restore());
        var pause=new ToolStripMenuItem("Pause"){CheckOnClick=true};
        pause.CheckedChanged+=(o,e)=>{paused=pause.Checked;status.Text=paused?"Paused":device;};
        menu.Items.Add(pause);menu.Items.Add("Exit",null,(o,e)=>{Restore();Close();});tray.ContextMenuStrip=menu;
        Resize+=(o,e)=>{if(WindowState==FormWindowState.Minimized)Hide();};
        FormClosing+=(o,e)=>{if(e.CloseReason==CloseReason.UserClosing&&!Discard()){e.Cancel=true;return;}closing=true;tray.Visible=false;tray.Dispose();};
        Shown+=(o,e)=>{
            if(preview){Fill(Slot.Defaults(false),false);status.Text="Preview only";tray.Visible=true;return;}
            tray.Visible=true;LoadProfile(0);LoadProfile(1);status.Text=device;
            var t=new Thread(()=>Tablet.Listen(s=>UI(()=>{device=s;status.Text=paused?"Paused":s;}),HandleReport)){IsBackground=true};t.Start();
        };
        ResumeLayout(true);
    }
    [STAThread] public static void Main(string[] args) {
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        bool preview=args.Contains("--preview");
        bool fresh;
        using(var guard=new Mutex(false,preview?"Local\\DialFlipPreview":"Local\\KamvasClipDials",out fresh)) {
            if(!fresh){MessageBox.Show("DialFlip or the original helper is already running. Check the tray or stop the old helper first.");return;}
            Application.Run(new Editor(preview));
        }
    }
}
