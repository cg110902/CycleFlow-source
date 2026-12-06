using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
namespace CycleTool {
 public static class Tests {
  class Fake:IFlowOutput{public HashSet<int> Held=new HashSet<int>();public List<string> Log=new List<string>();public bool Fail;public int FailLane=-1;public void Down(int lane,Chord c){if(Fail||lane==FailLane)throw new Exception("test output failure");if(!Held.Add(lane))throw new Exception("overlap");Log.Add(lane+"+"+c);}public void Up(int lane){if(Held.Remove(lane))Log.Add(lane+"-");}}
  static int n;static void Check(bool v,string s){if(!v)throw new Exception("FAILED: "+s);Console.WriteLine("PASS "+(++n)+" "+s);}
  static void Reject(Action a,string s){try{a();}catch{Check(true,s);return;}Check(false,s);}
  static ActionSpec A(string k,string mode,double sec){return new ActionSpec{Key=k,Mode=mode,Seconds=sec};}
  public static int Run(){try{
   var p=new Profile();p.Validate();Check(p.Steps.Count==5,"five requested example steps");Check(p.Steps[0].A.Enabled&&p.Steps[0].B.Enabled,"first step enables two independent keys");
   var o=new Fake();var e=new FlowEngine(o,p);Check(!e.Read(0).Running,"starts stopped");Check(e.Key((int)Keys.F8,false,false,false,0),"F8 starts directly");e.Tick(0);Check(o.Held.SetEquals(new[]{0,1}),"both keys start in same scheduler tick");Check(o.Log.Contains("0+F5")&&o.Log.Contains("1+P"),"F5 and P emitted");
   e.Tick(50);Check(o.Held.Count==0,"repeat releases both pulses");e.Tick(100);Check(o.Held.Count==2,"repeat reissues both keys");e.Tick(10000);Check(e.Read(10000).Index==1&&o.Held.Count==0,"10 second dual action transitions to C");
   e.Tick(10001);Check(o.Log.Last()=="0+C","C taps once");int c=o.Log.Count(x=>x=="0+C");e.Tick(10051);Check(e.Read(10051).Waiting&&o.Held.Count==0,"C releases then waits");e.Tick(15050);Check(e.Read(15050).Index==1,"wait lasts full five seconds");e.Tick(15051);Check(e.Read(15051).Index==2,"next step after C plus wait");e.Tick(15052);Check(o.Log.Last()=="0+W"&&o.Held.SetEquals(new[]{0}),"W hold begins");e.Tick(18050);Check(o.Held.Count==1,"W remains held for three seconds");e.Tick(18051);Check(o.Held.Count==0&&e.Read(18051).Index==3,"W releases before next step");
   e.Tick(18053);Check(o.Log.Last()=="0+0","numeric zero key");e.Tick(18103);Check(e.Read(18103).Index==4,"50ms zero tap completes");e.Tick(18104);e.Tick(18154);Check(e.Read(18154).Index==0&&e.Read(18154).Loops==1,"last step wraps forever");Check(o.Log.Count(x=>x=="0+C")==c,"single tap not repeated");
   e.Tick(18155);e.Key((int)Keys.Pause,false,false,false,18156);Check(!e.Read(18156).Running&&o.Held.Count==0,"Pause releases both lanes");e.Toggle(20000);e.Tick(20000);Check(e.Read(20000).Index==0,"restart begins at first step");e.Key((int)Keys.F8,false,false,false,20001);Check(!e.Read(0).Running&&o.Held.Count==0,"F8 stops and releases");
   p.Steps=new List<Step>{new Step{A=A("Q","hold",1),B=A("E","hold",3),WaitSeconds=2}};e.Apply(p);e.Toggle(0);e.Tick(0);e.Tick(1000);Check(!o.Held.Contains(0)&&o.Held.Contains(1),"shorter independent lane releases first");Check(!e.Read(1000).Waiting,"does not wait until both actions finish");e.Tick(3000);Check(e.Read(3000).Waiting&&Math.Abs(e.Read(3000).Remaining-2)<.01,"wait starts after longer lane");e.Tick(5000);Check(e.Read(5000).Loops==1,"parallel step duration uses max not sum");
   p.Steps=new List<Step>{new Step{A=new ActionSpec{Enabled=false},B=new ActionSpec{Enabled=false},WaitSeconds=.1}};e.Apply(p);e.Toggle(0);int before=o.Log.Count;e.Tick(0);Check(e.Read(0).Waiting&&o.Log.Count==before,"pure wait emits no keys");e.Tick(100);Check(e.Read(100).Loops==1,"pure wait cycles");
   p=new Profile();p.Steps[0].Enabled=false;e.Apply(p);e.Toggle(0);Check(e.Read(0).Index==1,"disabled first step skipped");e.Tick(0);e.Apply(new Profile());Check(!e.Read(0).Running&&o.Held.Count==0,"applying saved profile stops and releases");
   p=new Profile();p.Steps=new List<Step>{new Step{A=A("Q","tap",1)}};p.Steps[0].A.PressMs=1;e.Apply(p);e.Toggle(0);before=o.Log.Count;e.Tick(100);Check(o.Log.Count>before&&o.Held.Contains(0),"short tap is not skipped by startup latency");e.Tick(101);Check(!o.Held.Contains(0),"one millisecond tap releases");
   e.Apply(new Profile());e.Toggle(0);o.Fail=true;e.Tick(0);Check(!e.Read(0).Running&&e.Read(0).Error!=""&&o.Held.Count==0,"output failure releases and stops");o.Fail=false;
   e.Apply(new Profile());e.Toggle(0);o.FailLane=1;e.Tick(0);Check(!e.Read(0).Running&&o.Held.Count==0,"second-lane failure releases first lane");o.FailLane=-1;
   Reject(()=>{var q=new Profile();q.Steps.ForEach(s=>s.Enabled=false);q.Validate();},"all disabled rejected");
   Reject(()=>{var q=new Profile();q.Steps[0].B.Key="F5";q.Validate();},"duplicate simultaneous primary key rejected");
   Reject(()=>{var q=new Profile();q.Steps[0].B.Key="F8";q.Validate();},"global output feedback rejected");
   Reject(()=>{var q=new Profile();q.Steps[0].A.Key="Shift+F5";q.Validate();},"inconsistent parallel modifiers rejected");
   Reject(()=>{var q=new Profile();q.Steps[0].A.Seconds=0;q.Validate();},"zero repeat window rejected");
   Reject(()=>{var q=new Profile();q.Steps[0].A.Hz=501;q.Validate();},"frequency cap validated");
   Reject(()=>{var q=new Profile();q.Steps[0].WaitSeconds=-1;q.Validate();},"negative wait rejected");
   Reject(()=>{var q=new Profile();q.Steps[0].WaitSeconds=double.NaN;q.Validate();},"NaN rejected");
   p=new Profile();var copy=p.Clone();copy.Steps[0].A.Key="Z";Check(p.Steps[0].A.Key=="F5","deep copy preserves original");Check(Chord.Parse("Ctrl+0").ToString()=="Ctrl+0","zero chord normalization");Reject(()=>Chord.Parse("Pause"),"emergency key cannot be output");
   e.Apply(new Profile());Check(!e.Key((int)Keys.F8,true,false,false,0),"global modifiers match exactly");
   var ck=new Fake();var cl=new ClickerEngine(ck,ClickerEngine.Lane);Check(!cl.On,"clicker starts off");
   cl.Configure(Chord.Parse("C"),10,50);cl.TurnOn(0);Check(cl.On,"clicker turns on");
   cl.Tick(0);Check(ck.Held.Contains(ClickerEngine.Lane)&&ck.Log.Contains("2+C"),"clicker presses its key on its own lane");
   cl.Tick(49);Check(ck.Held.Contains(ClickerEngine.Lane),"clicker holds through press window");
   cl.Tick(50);Check(!ck.Held.Contains(ClickerEngine.Lane),"clicker releases after hold");
   cl.Tick(99);Check(!ck.Held.Contains(ClickerEngine.Lane),"clicker waits out the rest of the period");
   cl.Tick(100);Check(ck.Log.Count(x=>x=="2+C")==2,"clicker repeats indefinitely");
   cl.TurnOff();Check(!cl.On&&!ck.Held.Contains(ClickerEngine.Lane),"clicker off releases held key");
   cl.Configure(Chord.Parse("C"),10,5000);Check(cl.GetPressMs()==50,"hold clamped to half period");
   ck.Fail=true;cl.Configure(Chord.Parse("C"),10,50);cl.TurnOn(0);cl.Tick(0);Check(!cl.On&&ck.Held.Count==0&&cl.Error!="","clicker output failure stops and releases");ck.Fail=false;
   var c5=new Fake();var cl5=new ClickerEngine(c5,ClickerEngine.Lane);cl5.Configure(Chord.Parse("C"),5,50);cl5.TurnOn(0);
   cl5.Tick(0);Check(c5.Held.Contains(ClickerEngine.Lane),"200ms interval clicker presses immediately");
   cl5.Tick(50);Check(!c5.Held.Contains(ClickerEngine.Lane),"200ms interval clicker releases after 50ms hold");
   cl5.Tick(150);Check(c5.Log.Count(x=>x=="2+C")==1,"200ms interval clicker idles between pulses");
   cl5.Tick(200);Check(c5.Log.Count(x=>x=="2+C")==2,"200ms interval clicker repeats exactly at 200ms");
   var c6=new Fake();var cl6=new ClickerEngine(c6,ClickerEngine.Lane2);cl6.Configure(Chord.Parse("0"),5,50);cl6.TurnOn(0);cl6.Tick(0);
   Check(c6.Held.Contains(ClickerEngine.Lane2)&&c6.Log.Contains("3+0"),"second clicker presses its own key on lane three");
   Check(c5.Held.Contains(ClickerEngine.Lane)&&c6.Held.Contains(ClickerEngine.Lane2),"two clickers hold their keys together");
   cl6.Tick(50);Check(!c6.Held.Contains(ClickerEngine.Lane2),"second clicker releases after hold");
   cl6.TurnOff();cl5.TurnOff();Check(!c5.Held.Contains(ClickerEngine.Lane)&&!c6.Held.Contains(ClickerEngine.Lane2),"stopping releases both clicker lanes");
   var rt=new Profile();rt.Steps[0].Name="往返测试";var dec=Store.DecodeProfiles(Store.EncodeProfiles(new List<Profile>{rt}));
   Check(dec.Count==1&&dec[0].GlobalKey=="F8"&&dec[0].Steps.Count==5&&dec[0].Steps[0].Name=="往返测试","profile export import round trip preserves steps");
   Check(Store.DecodeProfiles(Store.EncodeProfiles(new List<Profile>{new Profile(),new Profile()})).Count==2,"wrapped multi profile decode");
   Console.WriteLine("ALL "+n+" TESTS PASSED");return 0;
  }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}}
 }
}
