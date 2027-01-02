using System.Collections.Generic;
using System.Diagnostics;
namespace MacroDeck {
 // Section timing of a page switch for --switch-bench. Without TESTS every call is compiled away.
 // UI thread only. Nested sections are counted in their parent as well.
 internal static class PerfProbe {
#if TESTS
  // Section names in the order they were first entered, with their depth as indentation.
  internal static readonly List<string> Names=new List<string>();
  // Milliseconds per section since Start; null while nothing is measured.
  internal static Dictionary<string,double> Times;
  static readonly Stack<KeyValuePair<string,long>> open=new Stack<KeyValuePair<string,long>>();

  internal static void Start(){open.Clear();Times=new Dictionary<string,double>();}
  internal static Dictionary<string,double> Stop(){
   var result=Times;
   Times=null;
   return result;
  }
#endif

  [Conditional("TESTS")]
  public static void Begin(string name){
#if TESTS
   if(Times==null)return;
   string key=new string(' ',2*open.Count)+name;
   if(!Names.Contains(key))Names.Add(key);
   open.Push(new KeyValuePair<string,long>(key,Stopwatch.GetTimestamp()));
#endif
  }

  [Conditional("TESTS")]
  public static void End(){
#if TESTS
   if(Times==null||open.Count==0)return;
   var section=open.Pop();
   double spent;
   Times.TryGetValue(section.Key,out spent);
   Times[section.Key]=spent+(Stopwatch.GetTimestamp()-section.Value)*1000.0/Stopwatch.Frequency;
#endif
  }
 }
}
