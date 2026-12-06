using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace CycleTool {
 public class Chord {
  public int Key; public bool Ctrl,Alt,Shift;
  public static Chord Parse(string text) {
   var c=new Chord(); string[] parts=(text??"").Trim().ToUpperInvariant().Replace(" ","").Split('+');
   foreach(string p in parts) {
    if(p=="CTRL"||p=="CONTROL") c.Ctrl=true;
    else if(p=="ALT") c.Alt=true;
    else if(p=="SHIFT") c.Shift=true;
    else {
     if(c.Key!=0) throw new Exception("每个快捷键只能包含一个主键。");
     Keys k; string s=p;
     if(s.Length==1&&s[0]>='0'&&s[0]<='9') s="D"+s;
     if(s=="ESC") s="ESCAPE"; if(s=="SPACE")s="SPACE";
     if(!Enum.TryParse<Keys>(s,true,out k)) throw new Exception("不支持的按键："+p);
     c.Key=(int)k;
    }
   }
   if(c.Key<8||c.Key>254||IsModifier(c.Key)||c.Key==(int)Keys.LWin||c.Key==(int)Keys.RWin||c.Key==(int)Keys.Pause||c.Key==(int)Keys.PrintScreen)
    throw new Exception("请选择字母、数字、F1–F24 等主键；Pause 固定为紧急停止，暂不支持 Win、PrintScreen。");
   if(c.Key>=1&&c.Key<=6) throw new Exception("本版只支持键盘按键。");
   return c;
  }
  public static bool IsModifier(int k) { return k==16||k==17||k==18||(k>=160&&k<=165); }
  public override string ToString() {
   string s=((Keys)Key).ToString(); if(Key>=48&&Key<=57)s=((char)Key).ToString();
   return (Ctrl?"Ctrl+":"")+(Alt?"Alt+":"")+(Shift?"Shift+":"")+s;
  }
  public bool Match(int key,bool ctrl,bool alt,bool shift) { return Key==key&&Ctrl==ctrl&&Alt==alt&&Shift==shift; }
 }
 public class ActionSpec {
  public bool Enabled{get;set;} public string Key{get;set;} public string Mode{get;set;}
  public double Seconds{get;set;} public double Hz{get;set;} public double PressMs{get;set;}
  public ActionSpec(){Enabled=true;Key="F5";Mode="repeat";Seconds=10;Hz=10;PressMs=50;}
  public ActionSpec Clone(){return (ActionSpec)MemberwiseClone();}
  public double LengthMs{get{return Mode=="tap"?PressMs:Seconds*1000;}}
  public string Describe(){return !Enabled?"未启用":Key+" · "+(Mode=="tap"?"点按 "+PressMs+"ms":Mode=="hold"?"长按 "+Seconds+"s":"连点 "+Hz+"Hz / "+Seconds+"s");}
 }
 public class Step {
  public string Name{get;set;} public bool Enabled{get;set;} public double WaitSeconds{get;set;}
  public ActionSpec A{get;set;} public ActionSpec B{get;set;}
  public Step(){Name="新步骤";Enabled=true;WaitSeconds=0;A=new ActionSpec();B=new ActionSpec{Enabled=false,Key="P"};}
  public Step Clone(){return new Step{Name=Name,Enabled=Enabled,WaitSeconds=WaitSeconds,A=A.Clone(),B=B.Clone()};}
  public double LengthMs{get{return Math.Max(A.Enabled?A.LengthMs:0,B.Enabled?B.LengthMs:0)+WaitSeconds*1000;}}
 }
 public class Profile {
  public string Name{get;set;} public string GlobalKey{get;set;} public List<Step> Steps{get;set;}
  public Profile(){Name="示例流程";GlobalKey="F8";Steps=new List<Step>{
   new Step{Name="双键并行",A=new ActionSpec{Key="F5"},B=new ActionSpec{Key="P"}},
   new Step{Name="点按 C 后等待",A=new ActionSpec{Key="C",Mode="tap"},WaitSeconds=5},
   new Step{Name="前进",A=new ActionSpec{Key="W",Mode="hold",Seconds=3}},
   new Step{Name="点按数字 0",A=new ActionSpec{Key="0",Mode="tap"}},
   new Step{Name="点按 P",A=new ActionSpec{Key="P",Mode="tap"}}
  };}
  public Profile Clone(){return new Profile{Name=Name,GlobalKey=GlobalKey,Steps=Steps.Select(s=>s.Clone()).ToList()};}
  static void Range(double v,double min,double max,string msg){if(double.IsNaN(v)||double.IsInfinity(v)||v<min||v>max)throw new Exception(msg);}
  public void Validate(){
   if(string.IsNullOrWhiteSpace(Name)||Name.Length>40)throw new Exception("方案名为 1–40 个字符。");
   var g=Chord.Parse(GlobalKey);if(Steps==null||Steps.Count==0||Steps.Count>200||!Steps.Any(s=>s!=null&&s.Enabled))throw new Exception("需要 1–200 个步骤，至少启用一个。");
   foreach(var s in Steps){if(s==null||s.A==null||s.B==null)throw new Exception("步骤数据不完整。");
    Range(s.WaitSeconds,0,86400,"等待范围为 0–86400 秒。");
    foreach(var a in new[]{s.A,s.B}){if(!a.Enabled)continue;var c=Chord.Parse(a.Key);if(c.Key==g.Key)throw new Exception("动作按键不能与全局启停主键相同。");
     if(a.Mode!="tap"&&a.Mode!="hold"&&a.Mode!="repeat")throw new Exception("无效动作类型。");
     Range(a.Seconds,.001,86400,"动作持续时间范围为 0.001–86400 秒。");Range(a.Hz,1,500,"连点频率范围为 1–500 Hz。");Range(a.PressMs,1,5000,"点按按住时长范围为 1–5000ms。");
    }
    if(s.A.Enabled&&s.B.Enabled){var a=Chord.Parse(s.A.Key);var b=Chord.Parse(s.B.Key);if(a.Key==b.Key)throw new Exception("同一步的两个主键不能相同。");if(a.Ctrl!=b.Ctrl||a.Alt!=b.Alt||a.Shift!=b.Shift)throw new Exception("并行动作的 Ctrl/Alt/Shift 修饰组合必须一致，避免串键。");}
    if(s.Enabled&&s.LengthMs<1)throw new Exception("启用的步骤至少需要一个动作，或正数等待时间。");
   }
  }
 }
 public interface IFlowOutput {void Down(int lane,Chord c);void Up(int lane);} public sealed class Snapshot {public bool Running,Waiting;public int Index;public long Loops,Sent;public double Remaining;public string Error;}
 public sealed class FlowEngine {
  readonly object gate=new object();readonly IFlowOutput output;Profile p;bool running,waiting,pending;int index=-1;long loops,sent;double waitEnd,started;string error="";
  class Lane {public ActionSpec Spec;public Chord Key;public double End,Next,Release;public bool Held,Done,Fired;}
  Lane[] lanes=new Lane[2];
  public FlowEngine(IFlowOutput output,Profile profile){this.output=output;Apply(profile);}
  void Release(int i){if(lanes[i]!=null&&lanes[i].Held){output.Up(i);lanes[i].Held=false;}}
  void StopInternal(){running=false;waiting=false;Exception failure=null;for(int i=0;i<2;i++)try{output.Up(i);if(lanes[i]!=null)lanes[i].Held=false;}catch(Exception ex){failure=ex;}if(failure!=null)throw failure;}
  public void Stop(){lock(gate){try{StopInternal();}catch(Exception ex){error=ex.Message;}}}
  public void Apply(Profile profile){profile.Validate();lock(gate){StopInternal();p=profile.Clone();index=-1;error="";}}
  void Begin(int n,double now){index=n;started=now;waiting=false;pending=true;for(int i=0;i<2;i++){var a=i==0?p.Steps[n].A:p.Steps[n].B;lanes[i]=new Lane{Spec=a,Key=a.Enabled?Chord.Parse(a.Key):null,End=now+(a.Enabled?a.LengthMs:0),Next=now,Done=!a.Enabled};}}
  void Advance(double now){for(int i=0;i<2;i++)Release(i);int n=index+1;if(n>=p.Steps.Count){loops++;n=0;}while(!p.Steps[n].Enabled){n++;if(n>=p.Steps.Count){loops++;n=0;}}Begin(n,now);}
  public void Toggle(double now){lock(gate){if(running){StopInternal();return;}error="";loops=0;sent=0;int n=p.Steps.FindIndex(s=>s.Enabled);Begin(n,now);running=true;}}
  public bool Key(int key,bool ctrl,bool alt,bool shift,double now){lock(gate){if(key==(int)Keys.Pause){StopInternal();return true;}if(Chord.Parse(p.GlobalKey).Match(key,ctrl,alt,shift)){Toggle(now);return true;}return false;}}
  public void Tick(double now){lock(gate){if(!running)return;try{
   if(waiting){if(now>=waitEnd)Advance(now);else return;}
   if(pending){started=now;for(int i=0;i<2;i++){lanes[i].End=now+(lanes[i].Spec.Enabled?lanes[i].Spec.LengthMs:0);lanes[i].Next=now;}pending=false;}
   for(int i=0;i<2;i++){var l=lanes[i];if(l.Done)continue;
    if(now>=l.End){Release(i);l.Done=true;continue;}
    if(l.Held&&l.Spec.Mode!="hold"&&now>=l.Release){Release(i);if(l.Spec.Mode=="tap")l.Done=true;}
    if(l.Done)continue;
    if(!l.Held&&(!l.Fired||l.Spec.Mode=="repeat")&&now>=l.Next){output.Down(i,l.Key);l.Held=true;l.Fired=true;sent++;double period=1000/l.Spec.Hz;l.Release=now+(l.Spec.Mode=="tap"?l.Spec.PressMs:Math.Min(l.Spec.PressMs,period*.5));l.Next=now+period;}
   }
   if(lanes.All(l=>l.Done)){double end=started+Math.Max(p.Steps[index].A.Enabled?p.Steps[index].A.LengthMs:0,p.Steps[index].B.Enabled?p.Steps[index].B.LengthMs:0);waitEnd=end+p.Steps[index].WaitSeconds*1000;waiting=true;if(now>=waitEnd)Advance(now);}
  }catch(Exception ex){error=ex.Message;try{StopInternal();}catch{}running=false;}}}
  public Snapshot Read(double now){lock(gate){return new Snapshot{Running=running,Waiting=waiting,Index=index,Loops=loops,Sent=sent,Error=error,Remaining=running?Math.Max(0,(waiting?waitEnd:started+Math.Max(p.Steps[index].A.Enabled?p.Steps[index].A.LengthMs:0,p.Steps[index].B.Enabled?p.Steps[index].B.LengthMs:0))-now)/1000:0};}}
 }
 public sealed class ClickerEngine {
  public const int Lane=2;public const int Lane2=3;
  readonly object gate=new object();readonly IFlowOutput output;readonly int lane;Chord chord;double hz=10,pressMs=50;bool on,held;double next,release;long sent;string error="";
  public ClickerEngine(IFlowOutput output,int lane){this.output=output;this.lane=lane;}
  public void Configure(Chord c,double frequency,double holdMs){lock(gate){chord=c;hz=Math.Max(1,Math.Min(500,frequency));pressMs=Math.Max(1,Math.Min(holdMs,500.0/hz));}}
  public bool On{get{lock(gate){return on;}}}
  public long Sent{get{lock(gate){return sent;}}}
  public string Error{get{lock(gate){return error;}}}
  public double GetPressMs(){lock(gate){return pressMs;}}
  public string Describe(){lock(gate){return chord==null?"":chord+" · 每"+(1000.0/hz).ToString("0.#")+"ms";}}
  public void TurnOn(double now){lock(gate){if(chord==null)return;on=true;next=now;error="";}}
  public void TurnOff(){lock(gate){on=false;if(held){try{output.Up(lane);}catch{}held=false;}}}
  public void Tick(double now){lock(gate){if(!on||chord==null)return;try{
   if(held){if(now<release)return;output.Up(lane);held=false;}
   if(now<next)return;
   output.Down(lane,chord);held=true;sent++;release=now+pressMs;next=now+1000.0/hz;
  }catch(Exception ex){error=ex.Message;on=false;if(held){try{output.Up(lane);}catch{}held=false;}}}}
 }
}
