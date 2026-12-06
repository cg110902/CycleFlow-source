using System;
using System.Collections.Generic;
using System.Drawing;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Media;
using System.Threading;
using System.Windows.Forms;

namespace CycleTool {
 public static class Theme {
  public static Color Bg=Color.FromArgb(23,24,43),Panel=Color.FromArgb(35,36,60),Field=Color.FromArgb(43,44,72),Accent=Color.FromArgb(112,92,255),Text=Color.FromArgb(229,230,249),Muted=Color.FromArgb(139,148,182),Green=Color.FromArgb(37,212,173),Orange=Color.FromArgb(255,172,52),Red=Color.FromArgb(247,70,84);
  static readonly string FontName=FontFamily.Families.Any(f=>f.Name=="Microsoft YaHei UI")?"Microsoft YaHei UI":"Noto Sans CJK SC";
  public static Font Font(float size=10, bool bold=false){return new Font(FontName,size,bold?FontStyle.Bold:FontStyle.Regular);}
  public static Button Button(string text,int x,int y,int w,int h,Control parent,Action click,Color? color=null){
   var b=new Button{Text=text,Bounds=new Rectangle(x,y,w,h),BackColor=color??Field,ForeColor=Text,FlatStyle=FlatStyle.Flat,Font=Font(9),UseCompatibleTextRendering=true,Cursor=Cursors.Hand,TabStop=true};
   b.FlatAppearance.BorderColor=color??Accent;b.FlatAppearance.BorderSize=1;b.Click+=(s,e)=>click();parent.Controls.Add(b);return b;
  }
  public static Label Label(string text,int x,int y,int w,int h,Control parent,Color? color=null,float size=10,bool bold=false){var l=new Label{Text=text,Bounds=new Rectangle(x,y,w,h),ForeColor=color??Muted,BackColor=Color.Transparent,Font=Font(size,bold),TextAlign=ContentAlignment.MiddleLeft};parent.Controls.Add(l);return l;}
 }
 public sealed class FloatWindow:Form {
  Label title,detail; Point drag; public Action<Point> Moved;
  public FloatWindow(){FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;ShowInTaskbar=false;TopMost=true;Size=new Size(360,68);BackColor=Theme.Bg;Opacity=.94;
   title=Theme.Label("● 待机",12,6,336,26,this,Theme.Orange,11,true);
   detail=Theme.Label("",12,32,336,28,this,null,9);
   MouseEventHandler down=(s,e)=>{if(e.Button==MouseButtons.Left)drag=e.Location;};
   MouseEventHandler move=(s,e)=>{if(e.Button==MouseButtons.Left){Location=new Point(Left+e.X-drag.X,Top+e.Y-drag.Y);if(Moved!=null)Moved(Location);}};
   MouseDown+=down;MouseMove+=move;title.MouseDown+=down;title.MouseMove+=move;detail.MouseDown+=down;detail.MouseMove+=move;
  }
  protected override bool ShowWithoutActivation{get{return true;}}
  protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000000|0x80;return p;}}
  public void UpdateState(string t,string d,bool running){title.Text=t;detail.Text=d;title.ForeColor=running?Theme.Green:Theme.Orange;}
 }
 public sealed class CaptureDialog:Form {
  public string Result; Label value; string candidate;
  public CaptureDialog(string current){Text="录制按键";Font=Theme.Font();Size=new Size(420,220);StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;BackColor=Theme.Panel;ForeColor=Theme.Text;KeyPreview=true;
   Theme.Label("请按下快捷键（支持 Ctrl / Alt / Shift 组合）",20,15,375,34,this,Theme.Muted,10);
   value=Theme.Label(current,20,59,375,43,this,Theme.Accent,20,true);
   Theme.Label("Pause 保留为紧急停止；按 Esc 取消",20,106,375,22,this);
   var ok=Theme.Button("确认",205,140,85,30,this,()=>{if(candidate!=null){Result=candidate;DialogResult=DialogResult.OK;}},Theme.Accent);
   var cancel=Theme.Button("取消",300,140,85,30,this,()=>{DialogResult=DialogResult.Cancel;});CancelButton=cancel;
   KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape){DialogResult=DialogResult.Cancel;return;}if(Chord.IsModifier((int)e.KeyCode))return;
    string k=(e.Control?"Ctrl+":"")+(e.Alt?"Alt+":"")+(e.Shift?"Shift+":"")+e.KeyCode;
    try{candidate=Chord.Parse(k).ToString();value.Text=candidate;ok.Focus();}catch(Exception ex){value.Font=Theme.Font(9);value.Text=ex.Message;}e.SuppressKeyPress=true;};
  }
 }
 public sealed class ClickerDialog:Form {
  public string KeyText,Key2Text;public double Interval,Interval2,Ms,Ms2;public bool Enable2;
  Button key,key2;NumericUpDown interval,interval2,ms,ms2;CheckBox enable2;string globalKey;
  public ClickerDialog(string k,double iv,double m,string k2,double iv2,double m2,bool en2,string gkey){Text="连点器设置";Font=Theme.Font();Size=new Size(560,436);StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;BackColor=Theme.Panel;ForeColor=Theme.Text;
   globalKey=gkey;
   Theme.Label("连点器跟随流程启停键：开始循环即开始连点，停止即停",20,14,510,30,this,Theme.Text,12,true);
   Theme.Label("第一个按键",20,64,92,28,this,Theme.Text);key=Theme.Button(k,116,58,112,36,this,()=>Record(key));key.Font=Theme.Font(13,true);
   Theme.Label("间隔ms",240,64,58,28,this);interval=Num(302,58,95,2,1000,0);
   Theme.Label("按住ms",408,64,58,28,this);ms=Num(468,58,72,1,5000,0);
   enable2=new CheckBox{Text="启用第二个按键",Checked=en2,ForeColor=Theme.Text,Bounds=new Rectangle(20,114,200,28)};Controls.Add(enable2);
   key2=Theme.Button(k2,116,146,112,36,this,()=>Record(key2));key2.Font=Theme.Font(13,true);
   Theme.Label("间隔ms",240,152,58,28,this);interval2=Num(302,146,95,2,1000,0);
   Theme.Label("按住ms",408,152,58,28,this);ms2=Num(468,146,72,1,5000,0);
   Theme.Label("两个按键全程无限循环点击，与流程步骤同时进行、互不影响；Pause 急停全部。\n按住时长超过间隔一半时自动缩短，保证松开间隙；连点按键不能与流程启停键相同，两个连点按键也不能相同。",20,196,510,52,this,null,9);
   var cancel=Theme.Button("取消",420,352,110,32,this,()=>DialogResult=DialogResult.Cancel);CancelButton=cancel;
   Theme.Button("应用",300,352,110,32,this,Apply,Theme.Accent);
   enable2.CheckedChanged+=(s,e)=>Sync2();Sync2();
  }
  void Sync2(){bool v=enable2.Checked;key2.Enabled=v;interval2.Enabled=v;ms2.Enabled=v;}
  void Record(Button b){using(var d=new CaptureDialog(b.Text)){if(d.ShowDialog(this)==DialogResult.OK)b.Text=d.Result;}}
  void Apply(){try{var kc=Chord.Parse(key.Text);var g=Chord.Parse(globalKey);
   if(kc.Key==g.Key)throw new Exception("连点器按键不能与流程启停键相同，会互相干扰。");
   var k2c=enable2.Checked?Chord.Parse(key2.Text):null;
   if(k2c!=null){if(k2c.Key==g.Key)throw new Exception("第二个连点按键不能与流程启停键相同。");if(k2c.Key==kc.Key)throw new Exception("两个连点按键不能相同。");}
   KeyText=key.Text;Interval=(double)interval.Value;Ms=(double)ms.Value;Enable2=enable2.Checked;Key2Text=key2.Text;Interval2=(double)interval2.Value;Ms2=(double)ms2.Value;
   DialogResult=DialogResult.OK;
  }catch(Exception ex){MessageBox.Show(this,ex.Message,"无法应用",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
  NumericUpDown Num(int x,int y,int w,decimal min,decimal max,int dec){var n=new NumericUpDown{Bounds=new Rectangle(x,y,w,29),Minimum=min,Maximum=max,DecimalPlaces=dec,BackColor=Theme.Field,ForeColor=Theme.Text,BorderStyle=BorderStyle.FixedSingle};Controls.Add(n);return n;}
 }
 public sealed class HotkeyWatch{public int Id;public Chord Chord;public bool Registered;public bool Prev;}
 public sealed class ActionEditor:Panel {
  CheckBox enabled;Button key;ComboBox mode;NumericUpDown seconds,hz,press;bool loading;
  public Action Changed;public Action<Button> Record;
  public ActionEditor(string title){Size=new Size(474,189);BackColor=Theme.Field;
   enabled=new CheckBox{Text=title,Bounds=new Rectangle(16,8,180,28),ForeColor=Theme.Text,Font=Theme.Font(11,true)};Controls.Add(enabled);
   key=Theme.Button("F5",16,47,145,38,this,()=>{if(Record!=null)Record(key);});key.Font=Theme.Font(14,true);
   mode=new ComboBox{Bounds=new Rectangle(180,50,272,30),DropDownStyle=ComboBoxStyle.DropDownList,BackColor=Theme.Panel,ForeColor=Theme.Text,FlatStyle=FlatStyle.Flat};mode.Items.AddRange(new object[]{"点按一次","连续点按","长按不松"});Controls.Add(mode);
   Theme.Label("持续时间（秒）",16,95,140,23,this);Theme.Label("频率（Hz）",178,95,130,23,this);Theme.Label("点按按住（ms）",326,95,138,23,this);
   seconds=Num(16,122,143,.001m,86400,3);hz=Num(178,122,130,1,500,1);press=Num(326,122,126,1,5000,0);
   Theme.Label("连点时按住时长会限制为周期的一半；长按不使用频率。",16,158,440,24,this,null,8);
   enabled.CheckedChanged+=(s,e)=>Notify();mode.SelectedIndexChanged+=(s,e)=>Notify();seconds.ValueChanged+=(s,e)=>Notify();hz.ValueChanged+=(s,e)=>Notify();press.ValueChanged+=(s,e)=>Notify();
  }
  NumericUpDown Num(int x,int y,int w,decimal min,decimal max,int decimals){var n=new NumericUpDown{Bounds=new Rectangle(x,y,w,29),Minimum=min,Maximum=max,DecimalPlaces=decimals,BackColor=Theme.Panel,ForeColor=Theme.Text,BorderStyle=BorderStyle.FixedSingle,Increment=decimals==3?.1m:1m};Controls.Add(n);return n;}
  void Notify(){key.Enabled=enabled.Checked;mode.Enabled=enabled.Checked;seconds.Enabled=enabled.Checked&&mode.SelectedIndex!=0;hz.Enabled=enabled.Checked&&mode.SelectedIndex==1;press.Enabled=enabled.Checked&&mode.SelectedIndex!=2;if(!loading&&Changed!=null)Changed();}
  public void LoadSpec(ActionSpec a){loading=true;enabled.Checked=a.Enabled;key.Text=a.Key;mode.SelectedIndex=a.Mode=="tap"?0:a.Mode=="repeat"?1:2;seconds.Value=(decimal)a.Seconds;hz.Value=(decimal)a.Hz;press.Value=(decimal)a.PressMs;loading=false;Notify();}
  public ActionSpec Read(){return new ActionSpec{Enabled=enabled.Checked,Key=key.Text,Mode=mode.SelectedIndex==0?"tap":mode.SelectedIndex==1?"repeat":"hold",Seconds=(double)seconds.Value,Hz=(double)hz.Value,PressMs=(double)press.Value};}
  public void Recorded(){Notify();}
 }
 public sealed class MainForm:Form {
  NativeInput native;FlowEngine engine;Settings settings;Profile draft;ListView list;ComboBox schemes;TextBox stepName;CheckBox stepEnabled,floatCheck,targetCheck;NumericUpDown wait;
  ActionEditor actionA,actionB;Button hotkey,run;Label state,detail,saveState,editorTitle,backendLabel,footer;FloatWindow floating;
  System.Windows.Forms.Timer timer;readonly Stopwatch clock=Stopwatch.StartNew();readonly AutoResetEvent wake=new AutoResetEvent(false);
  Thread worker;volatile bool closing;bool loading;volatile bool dirty,capture;int selected=-1;IntPtr target;volatile bool targetLocked;int captureTicks;bool previousRunning;
  ClickerEngine clicker,clicker2;CheckBox clickerCheck;Label clickerInfo;volatile HotkeyWatch[] watches;string hotkeyRegFail="";bool adminRestart,warnedElevated;double lastFlowHot=-1e7,lastPauseHot=-1e7;readonly bool preview;
  public MainForm(bool preview){this.preview=preview;settings=preview?new Settings():Store.Load();draft=settings.Profiles[settings.Selected].Clone();Text="轮换流程 · CycleFlow 0.7";ClientSize=new Size(1220,819);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;BackColor=Theme.Bg;ForeColor=Theme.Text;Font=Theme.Font();AutoScaleMode=AutoScaleMode.Dpi;
   Build();native=new NativeInput(preview);engine=new FlowEngine(native,draft);clicker=new ClickerEngine(native,ClickerEngine.Lane);clicker.Configure(Chord.Parse(settings.ClickerKey),1000.0/settings.ClickerIntervalMs,settings.ClickerMs);clicker2=new ClickerEngine(native,ClickerEngine.Lane2);clicker2.Configure(Chord.Parse(settings.Clicker2Key),1000.0/settings.Clicker2IntervalMs,settings.Clicker2Ms);
   native.OnKey=(k,c,a,s)=>{if(capture||closing)return false;var ws=watches;if(ws==null)return false;int hit=0;foreach(var w in ws)if(w.Chord.Match(k,c,a,s)){if(!w.Registered)hit=w.Id;break;}
    if(hit==0||(hit==1&&dirty))return false;
    try{BeginInvoke((Action)(()=>HandleHotkeyPress(hit)));}catch{return false;}return true;};
   native.Background=settings.BackgroundMode;backendLabel.Text=native.Background?"● 后台 PostMessage":(native.DriverReady?"● Interception 驱动已连接":"● 标准输入 · 无驱动");backendLabel.ForeColor=native.Background?Theme.Green:native.DriverReady?Theme.Green:Theme.Orange;
   floating=new FloatWindow();floating.Location=new Point(settings.FloatX,settings.FloatY);if(!Screen.AllScreens.Any(s=>s.WorkingArea.IntersectsWith(new Rectangle(floating.Location,floating.Size))))floating.Location=new Point(50,80);floating.Moved=p=>{settings.FloatX=p.X;settings.FloatY=p.Y;};
   RefreshSchemes();Rebuild(0);RefreshHotkeys();UpdateClickerUi();timer=new System.Windows.Forms.Timer{Interval=50};timer.Tick+=(s,e)=>RefreshState();
   Shown+=(s,e)=>{if(preview){Close();return;}NativeInput.timeBeginPeriod(1);worker=new Thread(Work){IsBackground=true};worker.Start();timer.Start();if(settings.Float)floating.Show(this);if(Store.LoadWarning!="")MessageBox.Show(this,Store.LoadWarning);};
   FormClosing+=(s,e)=>{if(!preview&&!adminRestart&&!Discard()){e.Cancel=true;return;}closing=true;timer.Stop();clicker.TurnOff();clicker2.TurnOff();engine.Stop();UnregisterOSHotkeys();wake.Set();if(worker!=null)worker.Join(2000);floating.Close();native.Dispose();if(!preview){NativeInput.timeEndPeriod(1);Persist();}};
  }
  void Build(){
   var header=new Panel{Bounds=new Rectangle(16,12,1188,48),BackColor=Color.FromArgb(19,20,37)};Controls.Add(header);
   Theme.Label("轮换流程",16,0,210,48,header,Theme.Text,17,true);Theme.Label("CYCLE FLOW  /  0.7",230,0,200,48,header,null,10);
   backendLabel=Theme.Label("输入后端",685,0,280,48,header,null,10);Theme.Button("输入 / 安全",982,9,118,31,header,Safety);Theme.Button("说明",1109,9,65,31,header,Help);
   var side=new Panel{Bounds=new Rectangle(16,76,206,725),BackColor=Theme.Panel};Controls.Add(side);
   Theme.Label("流程方案",16,12,175,24,side,null,10,true);schemes=new ComboBox{Bounds=new Rectangle(16,42,174,29),DropDownStyle=ComboBoxStyle.DropDownList,BackColor=Theme.Field,ForeColor=Theme.Text,FlatStyle=FlatStyle.Flat};side.Controls.Add(schemes);
   schemes.SelectedIndexChanged+=(s,e)=>{if(loading||schemes.SelectedIndex<0||schemes.SelectedIndex==settings.Selected)return;int i=schemes.SelectedIndex;if(!Discard()){RefreshSchemes();return;}Stop();settings.Selected=i;draft=settings.Profiles[i].Clone();dirty=false;RefreshSchemes();Rebuild(0);engine.Apply(draft);RefreshHotkeys();Persist();};
   Theme.Button("新建",16,85,52,28,side,()=>Manage("new"));Theme.Button("复制",77,85,52,28,side,()=>Manage("copy"));Theme.Button("删除",138,85,52,28,side,()=>Manage("delete"));Theme.Button("重命名方案",16,122,174,28,side,()=>Manage("rename"));
   Theme.Button("导入方案",16,157,85,28,side,ImportProfiles);Theme.Button("导出方案",105,157,85,28,side,ExportProfile);
   Theme.Label("流程启 / 停键",16,195,176,24,side,null,10,true);hotkey=Theme.Button("F8",16,228,174,45,side,()=>RecordHotkey());hotkey.Font=Theme.Font(17,true);hotkey.ForeColor=Theme.Accent;
   run=Theme.Button("▶ 开始循环",16,291,174,48,side,Toggle,Theme.Accent);run.Font=Theme.Font(13,true);
   Theme.Button("■ 紧急停止",16,351,174,38,side,Stop,Theme.Red);Theme.Label("固定急停：Pause",16,394,175,24,side,null,9);
   floatCheck=new CheckBox{Text="显示置顶浮窗",Checked=settings.Float,ForeColor=Theme.Text,Bounds=new Rectangle(16,440,175,29)};side.Controls.Add(floatCheck);floatCheck.CheckedChanged+=(s,e)=>{settings.Float=floatCheck.Checked;if(floating!=null){if(floatCheck.Checked)floating.Show(this);else floating.Hide();}};
   var soundCheck=new CheckBox{Text="启停提示音",Checked=settings.Sound,ForeColor=Theme.Text,Bounds=new Rectangle(16,470,175,27)};side.Controls.Add(soundCheck);soundCheck.CheckedChanged+=(s,e)=>settings.Sound=soundCheck.Checked;
   Theme.Label("连点器（跟随启停键）",16,505,176,24,side,Theme.Text,10,true);
   clickerCheck=new CheckBox{Text="启用连点器",Checked=settings.ClickerEnabled,ForeColor=Theme.Text,Bounds=new Rectangle(16,531,175,27)};side.Controls.Add(clickerCheck);
   clickerCheck.CheckedChanged+=(s,e)=>{settings.ClickerEnabled=clickerCheck.Checked;if(!clickerCheck.Checked){clicker.TurnOff();clicker2.TurnOff();}else if(engine.Read(clock.Elapsed.TotalMilliseconds).Running){clicker.TurnOn(clock.Elapsed.TotalMilliseconds);clicker2.TurnOn(clock.Elapsed.TotalMilliseconds);}Persist();UpdateClickerUi();};
   Theme.Button("连点器设置…",16,561,174,28,side,ClickerSettings);
   clickerInfo=Theme.Label("",16,593,178,36,side,null,8);
   Theme.Button("保存并应用流程",16,633,174,39,side,Save,Theme.Accent);saveState=Theme.Label("已保存",16,675,186,30,side,Theme.Green,9);
   Theme.Label("执行顺序",240,77,200,30,this,Theme.Text,13,true);Theme.Label("勾选启用步骤 · 双键同时开始",418,79,261,26,this,null,9);
   list=new ListView{Bounds=new Rectangle(240,116,442,465),View=View.Details,FullRowSelect=true,HideSelection=false,CheckBoxes=true,MultiSelect=false,BackColor=Theme.Panel,ForeColor=Theme.Text,BorderStyle=BorderStyle.None,HeaderStyle=ColumnHeaderStyle.Nonclickable,Font=Theme.Font(10)};
   var rowImages=new ImageList{ImageSize=new Size(1,40),ColorDepth=ColorDepth.Depth32Bit};rowImages.Images.Add(new Bitmap(1,40));list.SmallImageList=rowImages;list.OwnerDraw=true;
   list.DrawColumnHeader+=(s,e)=>{using(var brush=new SolidBrush(Theme.Panel))e.Graphics.FillRectangle(brush,e.Bounds);TextRenderer.DrawText(e.Graphics,e.Header.Text,Theme.Font(9,true),e.Bounds,Theme.Muted,TextFormatFlags.Left|TextFormatFlags.VerticalCenter);};
   list.DrawItem+=(s,e)=>{};
   list.DrawSubItem+=(s,e)=>{var rect=e.Bounds;using(var brush=new SolidBrush(e.Item.Selected?Theme.Field:Theme.Panel))e.Graphics.FillRectangle(brush,rect);if(e.ColumnIndex==0){ControlPaint.DrawCheckBox(e.Graphics,new Rectangle(rect.X+3,rect.Y+(rect.Height-14)/2,14,14),e.Item.Checked?ButtonState.Checked:ButtonState.Normal);rect.X+=24;rect.Width-=24;}TextRenderer.DrawText(e.Graphics,e.SubItem.Text,list.Font,rect,e.Item.ForeColor,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);};
   list.Columns.Add("步骤 / 名称",175);list.Columns.Add("按键",123);list.Columns.Add("动作 + 等待",138);Controls.Add(list);
   list.SelectedIndexChanged+=(s,e)=>{if(loading||list.SelectedIndices.Count==0)return;selected=list.SelectedIndices[0];LoadEditor();};
   list.ItemCheck+=(s,e)=>{if(loading)return;if(e.Index<draft.Steps.Count&&draft.Steps[e.Index].Enabled!=(e.NewValue==CheckState.Checked)){draft.Steps[e.Index].Enabled=e.NewValue==CheckState.Checked;loading=true;if(selected==e.Index)stepEnabled.Checked=e.NewValue==CheckState.Checked;loading=false;Changed();}};
   Theme.Button("＋ 添加",240,594,88,32,this,Add);Theme.Button("复制步骤",337,594,98,32,this,CopyStep);Theme.Button("删除",444,594,70,32,this,Delete);Theme.Button("↑",523,594,72,32,this,()=>MoveStep(-1));Theme.Button("↓",604,594,78,32,this,()=>MoveStep(1));
   var runtime=new Panel{Bounds=new Rectangle(240,691,442,90),BackColor=Theme.Panel};Controls.Add(runtime);state=Theme.Label("● 等待开始",14,6,414,31,runtime,Theme.Text,12,true);detail=Theme.Label("启停键开始 / 停止循环与连点；Pause 急停",14,40,414,34,runtime,null,9);
   var editor=new Panel{Bounds=new Rectangle(700,76,504,690),BackColor=Theme.Panel};Controls.Add(editor);
   editorTitle=Theme.Label("步骤编辑",16,10,285,29,editor,Theme.Text,13,true);stepEnabled=new CheckBox{Text="启用此步骤",Bounds=new Rectangle(360,12,132,28),ForeColor=Theme.Text};editor.Controls.Add(stepEnabled);
   stepName=new TextBox{Bounds=new Rectangle(16,53,472,30),BackColor=Theme.Field,ForeColor=Theme.Text,MaxLength=60,BorderStyle=BorderStyle.FixedSingle};editor.Controls.Add(stepName);
   actionA=new ActionEditor("按键 A"){Location=new Point(16,101)};actionB=new ActionEditor("按键 B（与 A 并行）"){Location=new Point(16,305)};editor.Controls.Add(actionA);editor.Controls.Add(actionB);
   actionA.Record=b=>RecordAction(b,actionA);actionB.Record=b=>RecordAction(b,actionB);actionA.Changed=EditorChanged;actionB.Changed=EditorChanged;
   Theme.Label("全部动作完成后，额外等待",16,510,260,29,editor,Theme.Text,10);wait=new NumericUpDown{Bounds=new Rectangle(290,510,145,29),Minimum=0,Maximum=86400,DecimalPlaces=3,Increment=.1m,BackColor=Theme.Field,ForeColor=Theme.Text};editor.Controls.Add(wait);Theme.Label("秒",445,510,35,29,editor);
   Theme.Label("可只启用 A，也可 A+B；两者都关时可作为纯等待步骤。\n先完成较短动作，等较长动作结束，再进入额外等待。",16,556,472,51,editor,null,9);
   Theme.Label("所有修改均需点击左侧“保存并应用流程”。",16,611,472,26,editor,Theme.Orange,9);
   stepName.TextChanged+=(s,e)=>EditorChanged();stepEnabled.CheckedChanged+=(s,e)=>EditorChanged();wait.ValueChanged+=(s,e)=>EditorChanged();
   footer=Theme.Label("",240,802,965,17,this,null,8);
  }
  void Stop(){if(engine!=null)engine.Stop();if(clicker!=null)clicker.TurnOff();if(clicker2!=null)clicker2.TurnOff();}
  void RefreshHotkeys(){var list=new List<HotkeyWatch>();try{list.Add(new HotkeyWatch{Id=1,Chord=Chord.Parse(draft.GlobalKey)});}catch{}
   list.Add(new HotkeyWatch{Id=3,Chord=new Chord{Key=(int)Keys.Pause}});
   var old=watches;foreach(var w in list){if(old!=null)foreach(var o in old)if(o.Id==w.Id&&o.Chord.Key==w.Chord.Key&&o.Chord.Ctrl==w.Chord.Ctrl&&o.Chord.Alt==w.Chord.Alt&&o.Chord.Shift==w.Chord.Shift)w.Prev=o.Prev;}
   watches=list.ToArray();RegisterOSHotkeys();}
  void RegisterOSHotkeys(){if(preview||closing||!IsHandleCreated||watches==null)return;UnregisterOSHotkeys();hotkeyRegFail="";
   foreach(var w in watches){uint mod=(uint)((w.Chord.Ctrl?2:0)|(w.Chord.Alt?1:0)|(w.Chord.Shift?4:0))|0x4000u;w.Registered=NativeInput.RegisterHotKey(Handle,w.Id,mod,(uint)w.Chord.Key);if(!w.Registered)hotkeyRegFail+=(hotkeyRegFail==""?"":"、")+w.Chord.ToString();}}
  void UnregisterOSHotkeys(){if(preview||!IsHandleCreated||watches==null)return;foreach(var w in watches){if(w.Registered)NativeInput.UnregisterHotKey(Handle,w.Id);w.Registered=false;}}
  protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);RegisterOSHotkeys();}
  protected override void OnHandleDestroyed(EventArgs e){base.OnHandleDestroyed(e);UnregisterOSHotkeys();}
  protected override void WndProc(ref Message m){if(m.Msg==0x0312){if(!closing&&!capture)HandleHotkeyPress((int)m.WParam.ToInt64());m.Result=IntPtr.Zero;return;}base.WndProc(ref m);}
  void HandleHotkeyPress(int id){if(capture||closing)return;double now=clock.Elapsed.TotalMilliseconds;
   if(id==1){if(dirty||now-lastFlowHot<80)return;lastFlowHot=now;ToggleFlow(now);}
   else{if(now-lastPauseHot<80)return;lastPauseHot=now;engine.Stop();clicker.TurnOff();clicker2.TurnOff();wake.Set();}}
  void ToggleFlow(double now){bool run=engine.Read(now).Running;
   if(!run&&native.Background&&(target==IntPtr.Zero||!NativeInput.IsWindow(target))){MessageBox.Show(this,"后台模式需要先绑定目标窗口：\n输入 / 安全 → 捕获目标窗口（3秒内切到目标）。","无法开始",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}
   if(run){clicker.TurnOff();clicker2.TurnOff();engine.Stop();}else{if(settings.ClickerEnabled){clicker.TurnOn(now);clicker2.TurnOn(now);}engine.Toggle(now);}wake.Set();UpdateClickerUi();}
  void UpdateClickerUi(){if(clickerInfo==null)return;
   string keys=settings.ClickerKey+"·每"+settings.ClickerIntervalMs.ToString("0.#")+"ms"+(settings.Clicker2Enabled?"＋"+settings.Clicker2Key+"·每"+settings.Clicker2IntervalMs.ToString("0.#")+"ms":"");
   clickerInfo.Text=((clicker.On||clicker2.On)?"● 连点中":"○ 待命")+"\n"+keys;
   clickerInfo.ForeColor=(clicker.On||clicker2.On)?Theme.Green:Theme.Muted;}
  void PollHotkeys(){var ws=watches;if(ws==null||capture||closing)return;bool cd=NativeInput.KeyPhysical(17),ad=NativeInput.KeyPhysical(18),sd=NativeInput.KeyPhysical(16);
   foreach(var w in ws){if(w.Registered)continue;bool down=cd==w.Chord.Ctrl&&ad==w.Chord.Alt&&sd==w.Chord.Shift&&NativeInput.KeyPhysical(w.Chord.Key);
    if(down&&!w.Prev){int id=w.Id;try{BeginInvoke((Action)(()=>HandleHotkeyPress(id)));}catch{}}
    w.Prev=down;}}
  void BeginCapture(){capture=true;native.Capture=true;UnregisterOSHotkeys();}
  void EndCapture(){capture=false;native.Capture=false;if(!closing)RefreshHotkeys();}
  void ClickerSettings(){BeginCapture();if(clicker.On)clicker.TurnOff();if(clicker2.On)clicker2.TurnOff();
   try{using(var f=new ClickerDialog(settings.ClickerKey,settings.ClickerIntervalMs,settings.ClickerMs,settings.Clicker2Key,settings.Clicker2IntervalMs,settings.Clicker2Ms,settings.Clicker2Enabled,draft.GlobalKey)){
    if(f.ShowDialog(this)==DialogResult.OK)try{
     settings.ClickerKey=f.KeyText;settings.ClickerIntervalMs=f.Interval;settings.ClickerMs=f.Ms;
     settings.Clicker2Key=f.Key2Text;settings.Clicker2IntervalMs=f.Interval2;settings.Clicker2Ms=f.Ms2;settings.Clicker2Enabled=f.Enable2;
     settings.NormalizeClicker(settings.Profiles);Store.Save(settings);
     clicker.Configure(Chord.Parse(settings.ClickerKey),1000.0/settings.ClickerIntervalMs,settings.ClickerMs);clicker2.Configure(Chord.Parse(settings.Clicker2Key),1000.0/settings.Clicker2IntervalMs,settings.Clicker2Ms);UpdateClickerUi();
    }catch(Exception ex){Error(ex);}
   }}finally{EndCapture();}}
  string FileNameSafe(string name){string n=string.IsNullOrWhiteSpace(name)?"方案":name;foreach(char c in Path.GetInvalidFileNameChars())n=n.Replace(c,'_');return n;}
  void ExportProfile(){BeginCapture();try{using(var d=new SaveFileDialog{Filter="CycleFlow 方案 (*.json)|*.json|所有文件 (*.*)|*.*",Title="导出当前方案",FileName=FileNameSafe(draft.Name)+".json"}){
   if(d.ShowDialog(this)!=DialogResult.OK)return;
   try{draft.Validate();File.WriteAllText(d.FileName,Store.EncodeProfiles(new List<Profile>{draft.Clone()}));MessageBox.Show(this,"已导出到：\n"+d.FileName,"导出完成",MessageBoxButtons.OK,MessageBoxIcon.Information);}catch(Exception ex){Error(ex);}
  }}finally{EndCapture();}}
  void ImportProfiles(){BeginCapture();try{using(var d=new OpenFileDialog{Filter="CycleFlow 方案 (*.json)|*.json|所有文件 (*.*)|*.*",Title="导入方案"}){
   if(d.ShowDialog(this)!=DialogResult.OK)return;
   try{var list=Store.DecodeProfiles(File.ReadAllText(d.FileName));if(list.Count==0)throw new Exception("文件中没有方案。");
    foreach(var p in list){p.Validate();string baseName=p.Name;int n=1;while(settings.Profiles.Any(x=>x.Name==p.Name))p.Name=baseName+" ("+(++n)+")";settings.Profiles.Add(p);}
    settings.NormalizeClicker(settings.Profiles);Store.Save(settings);Stop();
    settings.Selected=settings.Profiles.Count-1;draft=settings.Profiles[settings.Selected].Clone();dirty=false;
    RefreshSchemes();Rebuild(0);engine.Apply(draft);RefreshHotkeys();
    clicker.Configure(Chord.Parse(settings.ClickerKey),1000.0/settings.ClickerIntervalMs,settings.ClickerMs);clicker2.Configure(Chord.Parse(settings.Clicker2Key),1000.0/settings.Clicker2IntervalMs,settings.Clicker2Ms);UpdateClickerUi();
    MessageBox.Show(this,"已导入 "+list.Count+" 个方案，当前已切换到“"+draft.Name+"”。","导入完成",MessageBoxButtons.OK,MessageBoxIcon.Information);
   }catch(Exception ex){Error(ex);}
  }}finally{EndCapture();}}
  void RestartAsAdmin(){if(MessageBox.Show(this,"将以管理员权限重新启动 CycleFlow。\n配置自动保留，重启后需重新选择目标窗口。是否继续？","管理员重启",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
   try{string exe=Process.GetCurrentProcess().MainModule.FileName;if(string.IsNullOrEmpty(exe))throw new Exception("无法定位程序文件。");
    Process.Start(new ProcessStartInfo(exe){UseShellExecute=true,Verb="runas"});adminRestart=true;Close();}catch(Exception ex){Error(ex);}}
  void Changed(){if(loading)return;Stop();dirty=true;saveState.Text="● 未保存 · 请保存后运行";saveState.ForeColor=Theme.Orange;}
  void RefreshSchemes(){loading=true;schemes.Items.Clear();foreach(var p in settings.Profiles)schemes.Items.Add(p.Name);schemes.SelectedIndex=settings.Selected;loading=false;}
  string KeysText(Step s){return string.Join(" + ",new[]{s.A.Enabled?s.A.Key:null,s.B.Enabled?s.B.Key:null}.Where(x=>x!=null).ToArray());}
  void UpdateItem(int i){var s=draft.Steps[i];list.Items[i].Text=(i+1).ToString("00")+"  "+s.Name;list.Items[i].SubItems[1].Text=KeysText(s);list.Items[i].SubItems[2].Text=(s.LengthMs/1000).ToString("0.###")+"s";}
  void Rebuild(int pick){loading=true;list.Items.Clear();foreach(var s in draft.Steps){var it=new ListViewItem(new[]{"",KeysText(s),(s.LengthMs/1000).ToString("0.###")+"s"}){Checked=s.Enabled,ImageIndex=0};list.Items.Add(it);UpdateItem(list.Items.Count-1);}selected=Math.Max(0,Math.Min(pick,draft.Steps.Count-1));list.Items[selected].Selected=true;list.EnsureVisible(selected);hotkey.Text=draft.GlobalKey;loading=false;LoadEditor();saveState.Text=dirty?"● 未保存 · 请保存后运行":"✓ 已保存";saveState.ForeColor=dirty?Theme.Orange:Theme.Green;}
  void LoadEditor(){if(selected<0)return;loading=true;var s=draft.Steps[selected];editorTitle.Text="步骤 "+(selected+1).ToString("00")+"  / 编辑";stepName.Text=s.Name;stepEnabled.Checked=s.Enabled;actionA.LoadSpec(s.A);actionB.LoadSpec(s.B);wait.Value=(decimal)s.WaitSeconds;loading=false;}
  void EditorChanged(){if(loading||selected<0)return;var s=draft.Steps[selected];s.Name=stepName.Text;s.Enabled=stepEnabled.Checked;s.A=actionA.Read();s.B=actionB.Read();s.WaitSeconds=(double)wait.Value;bool old=loading;loading=true;list.Items[selected].Checked=s.Enabled;UpdateItem(selected);loading=old;Changed();}
  void Add(){Stop();draft.Steps.Add(new Step{Name="新步骤",A=new ActionSpec{Mode="tap"}});Changed();Rebuild(draft.Steps.Count-1);}
  void CopyStep(){if(selected<0)return;Stop();var s=draft.Steps[selected].Clone();s.Name+=" 副本";draft.Steps.Insert(selected+1,s);Changed();Rebuild(selected+1);}
  void Delete(){if(draft.Steps.Count<=1){MessageBox.Show(this,"至少保留一个步骤。");return;}Stop();draft.Steps.RemoveAt(selected);Changed();Rebuild(selected);}
  void MoveStep(int d){int n=selected+d;if(n<0||n>=draft.Steps.Count)return;Stop();var s=draft.Steps[selected];draft.Steps.RemoveAt(selected);draft.Steps.Insert(n,s);Changed();Rebuild(n);}
  void RecordAction(Button b,ActionEditor a){Stop();BeginCapture();try{using(var dlg=new CaptureDialog(b.Text)){if(dlg.ShowDialog(this)==DialogResult.OK){b.Text=dlg.Result;a.Recorded();EditorChanged();}}}finally{EndCapture();}}
  void RecordHotkey(){Stop();BeginCapture();try{using(var dlg=new CaptureDialog(draft.GlobalKey)){if(dlg.ShowDialog(this)==DialogResult.OK){draft.GlobalKey=dlg.Result;hotkey.Text=dlg.Result;Changed();}}}finally{EndCapture();}}
  void Save(){Stop();try{draft.Validate();var gc=Chord.Parse(draft.GlobalKey);
   if(Chord.Parse(settings.ClickerKey).Key==gc.Key)throw new Exception("连点器按键不能与流程启停键相同，会互相干扰。");
   var old=settings.Profiles[settings.Selected];settings.Profiles[settings.Selected]=draft.Clone();try{Store.Save(settings);}catch{settings.Profiles[settings.Selected]=old;throw;}engine.Apply(draft);dirty=false;RefreshHotkeys();saveState.Text="✓ 已保存 · 可按 "+draft.GlobalKey+" 开始";saveState.ForeColor=Theme.Green;}catch(Exception ex){Error(ex);}}
  bool Discard(){if(!dirty)return true;Stop();var r=MessageBox.Show(this,"流程有未保存修改。\n是：保存；否：放弃；取消：返回。","未保存",MessageBoxButtons.YesNoCancel);if(r==DialogResult.Cancel)return false;if(r==DialogResult.Yes){Save();return !dirty;}return true;}
  void Toggle(){if(dirty){MessageBox.Show(this,"请先保存流程，再开始执行。");return;}
   if(!warnedElevated&&!engine.Read(clock.Elapsed.TotalMilliseconds).Running&&!NativeInput.IsElevated()&&NativeInput.ForegroundLikelyElevated()){warnedElevated=true;
    MessageBox.Show(this,"当前前台窗口可能以管理员权限运行，普通权限的本程序可能无法向其发送按键，也可能收不到启停键。\n如需要，请在“输入 / 安全”里开启“每次启动自动请求管理员权限”。","权限提示",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
   ToggleFlow(clock.Elapsed.TotalMilliseconds);}
  void Work(){while(!closing){var s=engine.Read(clock.Elapsed.TotalMilliseconds);bool cOn=clicker.On||clicker2.On;
   if((s.Running||cOn)&&targetLocked&&(native.Background?!NativeInput.IsWindow(target):(NativeInput.GetForegroundWindow()!=target||!NativeInput.IsWindow(target)))){engine.Stop();clicker.TurnOff();clicker2.TurnOff();}
   PollHotkeys();clicker.Tick(clock.Elapsed.TotalMilliseconds);clicker2.Tick(clock.Elapsed.TotalMilliseconds);engine.Tick(clock.Elapsed.TotalMilliseconds);
   if(s.Running||cOn)Thread.Sleep(1);else wake.WaitOne(20);}}
  void RefreshState(){if(captureTicks>0){captureTicks--;if(captureTicks==0){target=NativeInput.GetForegroundWindow();native.BackgroundTarget=target;targetLocked=true;}}
   var s=engine.Read(clock.Elapsed.TotalMilliseconds);run.Text=s.Running?"■ 停止流程":"▶ 开始循环";run.BackColor=s.Running?Color.FromArgb(24,80,65):Theme.Accent;
   bool cOn=clicker.On||clicker2.On;
   string title=s.Running?"● "+(s.Index+1).ToString("00")+" "+draft.Steps[s.Index].Name:"● 已停止"+(cOn?" · 连点中":"");
   string desc=s.Running?(s.Waiting?"等待 ":"动作 ")+s.Remaining.ToString("0.0")+"s  ·  完成 "+s.Loops+" 轮":"再次开始将从第一步执行";
   if(cOn)desc+=" ｜ 连点 "+clicker.Describe()+(settings.Clicker2Enabled&&clicker2.On?" ＋ "+clicker2.Describe():"")+(clicker.Error!=""||clicker2.Error!=""?"（已出错停止）":"");
   state.Text=title;state.ForeColor=s.Running||cOn?Theme.Green:Theme.Text;detail.Text=desc;floating.UpdateState(title,desc,s.Running||cOn);
   UpdateClickerUi();
   for(int i=0;i<list.Items.Count;i++){list.Items[i].ForeColor=!draft.Steps[i].Enabled?Theme.Muted:s.Running&&s.Index==i?Theme.Green:Theme.Text;}
   string bgTitle="";if(native.Background&&target!=IntPtr.Zero){var sb=new System.Text.StringBuilder(128);NativeInput.GetWindowText(target,sb,128);bgTitle=sb.ToString();}
   footer.Text=(native.Background?"POSTMSG·后台":(native.UseDriver?"INTERCEPTION":"SENDINPUT"))+"  /  "+(native.Background?"后台定向："+(bgTitle==""?"未命名窗口":bgTitle):(targetLocked?"目标窗口保护开启":"当前前台窗口"))+"  /  本次调度 "+s.Sent+" 次"
    +(cOn?"  /  连点 "+(clicker.Sent+clicker2.Sent)+" 次":"")
    +(hotkeyRegFail!=""?"  /  热键被占用："+hotkeyRegFail:"")
    +(native.HookError!=""?"  /  钩子异常："+native.HookError:"")
    +(clicker.Error!=""?"  /  连点器："+clicker.Error:"")
    +(clicker2.Error!=""?"  /  连点器2："+clicker2.Error:"")
    +(captureTicks>0?"  /  请切换目标窗口："+Math.Ceiling(captureTicks/20.0)+"秒":"")+(s.Error!=""?"  /  "+s.Error:"");
   bool any=s.Running||cOn;if(any!=previousRunning){bool starting=any;if(settings.Sound)ThreadPool.QueueUserWorkItem(o=>{try{Console.Beep(starting?988:494,starting?140:200);}catch{try{SystemSounds.Beep.Play();}catch{}}});previousRunning=any;}
  }
  string NameDialog(string initial){using(var f=new Form{Text="流程名称",Size=new Size(360,160),StartPosition=FormStartPosition.CenterParent,BackColor=Theme.Panel,Font=Theme.Font(),FormBorderStyle=FormBorderStyle.FixedDialog}){var t=new TextBox{Text=initial,MaxLength=40,BackColor=Theme.Field,ForeColor=Theme.Text,Bounds=new Rectangle(18,18,308,30)};f.Controls.Add(t);Theme.Button("确定",220,63,106,31,f,()=>f.DialogResult=DialogResult.OK,Theme.Accent);return f.ShowDialog(this)==DialogResult.OK?t.Text.Trim():null;}}
  void Manage(string mode){Stop();if(!Discard())return;BeginCapture();try{if(mode=="delete"){if(settings.Profiles.Count<2){MessageBox.Show(this,"至少保留一个方案。");return;}if(MessageBox.Show(this,"删除当前流程？","确认",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;settings.Profiles.RemoveAt(settings.Selected);settings.Selected=0;}else{string n=NameDialog(mode=="new"?"新流程":settings.Profiles[settings.Selected].Name+(mode=="copy"?" 副本":""));if(string.IsNullOrWhiteSpace(n))return;if(settings.Profiles.Where((x,i)=>mode!="rename"||i!=settings.Selected).Any(x=>x.Name==n)){MessageBox.Show(this,"名称已存在。");return;}if(mode=="rename")settings.Profiles[settings.Selected].Name=n;else{var p=mode=="new"?new Profile():settings.Profiles[settings.Selected].Clone();p.Name=n;settings.Profiles.Add(p);settings.Selected=settings.Profiles.Count-1;}}draft=settings.Profiles[settings.Selected].Clone();dirty=false;RefreshSchemes();Rebuild(0);engine.Apply(draft);RefreshHotkeys();Persist();}finally{EndCapture();}}
  void Safety(){Stop();BeginCapture();try{using(var f=new Form{Text="输入与安全",Size=new Size(560,546),StartPosition=FormStartPosition.CenterParent,BackColor=Theme.Panel,Font=Theme.Font(),FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false}){
   Theme.Label("输出后端",20,16,140,30,f,Theme.Text);var combo=new ComboBox{Bounds=new Rectangle(180,18,330,30),DropDownStyle=ComboBoxStyle.DropDownList};combo.Items.AddRange(new object[]{"标准输入 SendInput","Interception 驱动"});combo.SelectedIndex=native.UseDriver?1:0;f.Controls.Add(combo);
   Theme.Label("驱动键盘设备",20,62,145,30,f,Theme.Text);var kb=new ComboBox{Bounds=new Rectangle(180,64,330,30),DropDownStyle=ComboBoxStyle.DropDownList};foreach(int id in native.Devices)kb.Items.Add("键盘 #"+id);if(kb.Items.Count>0)kb.SelectedIndex=Math.Max(0,native.Devices.IndexOf(native.Device));f.Controls.Add(kb);
   Theme.Label("输出模式",20,106,140,30,f,Theme.Text);var modeCombo=new ComboBox{Bounds=new Rectangle(180,108,330,30),DropDownStyle=ComboBoxStyle.DropDownList};modeCombo.Items.AddRange(new object[]{"前台焦点模式（默认）","后台窗口模式（实验性）"});modeCombo.SelectedIndex=native.Background?1:0;f.Controls.Add(modeCombo);
   targetCheck=new CheckBox{Text="目标窗口保护（前台模式：失焦立即停止）",Checked=targetLocked,ForeColor=Theme.Text,Bounds=new Rectangle(20,150,500,30)};f.Controls.Add(targetCheck);
   modeCombo.SelectedIndexChanged+=(s,e)=>{targetCheck.Enabled=modeCombo.SelectedIndex==0;};
   Theme.Button("捕获目标窗口（3秒后）",20,196,260,33,f,()=>{captureTicks=60;targetLocked=false;f.Close();});
   Theme.Label("点击捕获后切换到目标窗口。目标只在本次运行有效；后台模式也必须先绑定窗口。",20,240,500,29,f);
   Theme.Button("安装官方驱动",20,290,175,34,f,()=>Install());Theme.Button("应用",360,290,150,34,f,()=>f.Close(),Theme.Accent);
   Theme.Label("驱动未连接时不伪造就绪；不保证游戏接受任何模拟输入。",20,340,500,27,f,null,9);
   var elev=new CheckBox{Text="每次启动自动请求管理员权限（弹出系统确认）",Checked=settings.ElevateOnStart,ForeColor=Theme.Text,Bounds=new Rectangle(20,372,510,30)};f.Controls.Add(elev);
   Theme.Label("本程序权限："+(NativeInput.IsElevated()?"管理员（可向管理员权限窗口发送按键）":"标准（无法向管理员权限的窗口发送或接收按键）"),20,406,510,30,f,NativeInput.IsElevated()?Theme.Green:Theme.Orange,9);
   if(!NativeInput.IsElevated())Theme.Button("立即以管理员身份重启",20,438,210,32,f,RestartAsAdmin,Theme.Orange);
   Theme.Label("目标以管理员运行而本程序没有时请用管理员重启；\n反作弊游戏拦截模拟输入时可尝试驱动输出。",240,438,288,36,f,null,8);
   f.ShowDialog(this);settings.ElevateOnStart=elev.Checked;
   bool wantBg=modeCombo.SelectedIndex==1;
   if(wantBg&&target==IntPtr.Zero){MessageBox.Show(this,"后台模式需要先绑定目标窗口：\n请先点击“捕获目标窗口”并在 3 秒内切到目标，\n再重新打开本窗口选择后台模式。","提示",MessageBoxButtons.OK,MessageBoxIcon.Warning);wantBg=false;}
   native.Background=wantBg;native.BackgroundTarget=target;settings.BackgroundMode=wantBg;try{Store.Save(settings);}catch{}
   if(combo.SelectedIndex==1&&!native.DriverReady)MessageBox.Show(this,"驱动未连接，请安装并重启电脑后重新运行；当前使用标准输入。");native.UseDriver=combo.SelectedIndex==1&&native.DriverReady;if(kb.SelectedIndex>=0)native.Device=native.Devices[kb.SelectedIndex];
   if(native.Background)targetLocked=target!=IntPtr.Zero;else if(captureTicks==0)targetLocked=targetCheck.Checked&&target!=IntPtr.Zero;
   backendLabel.Text=native.Background?"● 后台 PostMessage":(native.UseDriver?"● Interception 驱动输出":"● 标准输入 SendInput");
  }}finally{EndCapture();}}
  void Install(){if(MessageBox.Show(this,"安装系统驱动需要管理员授权，成功后必须手动重启。\n不要为安装关闭系统安全保护。是否继续？","驱动安装",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;try{string p=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Drivers","install-interception.exe");var proc=Process.Start(new ProcessStartInfo(p,"/install"){UseShellExecute=true,Verb="runas",WorkingDirectory=Path.GetDirectoryName(p)});ThreadPool.QueueUserWorkItem(o=>{proc.WaitForExit();int exit=proc.ExitCode;proc.Dispose();if(!closing)BeginInvoke((Action)(()=>MessageBox.Show(this,"安装程序退出码："+exit+"。请核对安装结果；成功后手动重启电脑。")));});}catch(Exception ex){Error(ex);}}
  void Help(){Stop();string p=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"使用说明.txt");if(File.Exists(p))Process.Start(new ProcessStartInfo(p){UseShellExecute=true});else MessageBox.Show(this,"每步可启用一个或两个并行动作；连点器为独立功能。保存后按流程启停键开始循环，连点器快捷键控制连点，Pause 紧急停止全部。");}
  void Persist(){try{Store.Save(settings);}catch(Exception ex){Error(ex);}}
  void Error(Exception ex){Store.Log(ex);MessageBox.Show(this,ex.Message,"操作未完成",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
 }
 public static class Program {
  [STAThread]public static int Main(string[] args){if(args.Contains("--selftest"))return Tests.Run();if(Environment.OSVersion.Platform!=PlatformID.Win32NT&&!args.Contains("--preview"))return 1;
   if(!args.Contains("--preview")){try{var boot=Store.Load();if(boot.ElevateOnStart&&!NativeInput.IsElevated()){string exe=Process.GetCurrentProcess().MainModule.FileName;Process.Start(new ProcessStartInfo(exe){UseShellExecute=true,Verb="runas"});return 0;}}catch{MessageBox.Show("未能以管理员权限启动，本次将以标准权限运行。","提示",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
   bool created=false;Mutex mutex=null;
   for(int i=0;i<50&&!created;i++){if(mutex!=null)mutex.Dispose();mutex=new Mutex(false,"Local\\CycleFlow-v02");try{created=mutex.WaitOne(TimeSpan.Zero);}catch(AbandonedMutexException){created=true;}if(!created)Thread.Sleep(100);}
   if(!created){MessageBox.Show("流程工具已经运行。");return 0;}
   using(mutex){
#if NET10_0_OR_GREATER
   Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
#endif
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   Application.ThreadException+=(s,e)=>{Store.Log(e.Exception);MessageBox.Show(e.Exception.Message,"运行错误");Application.Exit();};
   try{using(var f=new MainForm(args.Contains("--preview")))Application.Run(f);return 0;}catch(Exception ex){Store.Log(ex);MessageBox.Show(ex.ToString(),"启动失败");return 1;}
  }}
 }
}
