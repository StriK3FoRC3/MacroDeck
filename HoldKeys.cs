using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
namespace MacroDeck {
 internal sealed class HeldKeyState {
  readonly Dictionary<string,ushort> owners=new Dictionary<string,ushort>();readonly Action<ushort,bool> emit;
  internal HeldKeyState(Action<ushort,bool> output){emit=output;}
  internal bool Contains(string owner){return owners.ContainsKey(owner);}
  internal void Toggle(string owner,ushort key){ushort previous;if(owners.TryGetValue(owner,out previous)){Release(owner);return;}if(!owners.Values.Contains(key))emit(key,false);owners.Add(owner,key);}
  internal void Release(string owner){ushort key;if(!owners.TryGetValue(owner,out key))return;if(owners.Values.Count(k=>k==key)==1)emit(key,true);owners.Remove(owner);}
  internal void ReleaseAll(){foreach(var owner in owners.Keys.ToArray())try{Release(owner);}catch{/* Keep failed releases tracked for the next cleanup attempt. */}}
 }
 public static class HoldKeys {
  static readonly HeldKeyState state=new HeldKeyState(Native.KeyEvent);
  public static ushort Parse(string text){Keys key;int number;if(!Enum.TryParse<Keys>(text??"",true,out key)||!Enum.IsDefined(typeof(Keys),key)||(number=(int)key)<8||number>254)throw new ArgumentException("Choose one keyboard key to hold.");return (ushort)number;}
  static string Owner(Binding b){return b.RuntimeKey??("hold:"+b.Value);}
  public static bool IsHeld(Binding b){return state.Contains(Owner(b));}
  public static void Toggle(Binding b){if(MacroSupport.Enabled)state.Toggle(Owner(b),Parse(b.Value));}
  public static void ReleaseAll(){state.ReleaseAll();}
 }
}
