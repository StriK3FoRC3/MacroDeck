using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;
namespace MacroDeck {
 public sealed class WindowsStartup {
  const string RunPath="Software\\Microsoft\\Windows\\CurrentVersion\\Run";
  const string ApprovalPath="Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\Run";
  readonly string command,legacy;public readonly string Name;
  public WindowsStartup(string executable){executable=Path.GetFullPath(executable);command="\""+executable+"\"";if(command.Length>260)throw new IOException("The app path is too long for Windows startup. Move the portable folder to a shorter path.");using(var sha=SHA256.Create())Name="MacroDeck-"+BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(executable.ToUpperInvariant()))).Replace("-","").Substring(0,16);legacy="MacroDeck-"+Convert.ToBase64String(Encoding.UTF8.GetBytes(executable.ToUpperInvariant())).Replace("=","");}
  bool EntryEnabled(string name){using(var key=Registry.CurrentUser.OpenSubKey(RunPath)){if(key==null||!string.Equals(key.GetValue(name) as string,command,StringComparison.OrdinalIgnoreCase))return false;}using(var approval=Registry.CurrentUser.OpenSubKey(ApprovalPath)){var state=approval==null?null:approval.GetValue(name) as byte[];return state==null||state.Length==0||state[0]==2||state[0]==6;}}
  public bool Enabled{get{return EntryEnabled(Name)||EntryEnabled(legacy);}}
  public void SetEnabled(bool enabled){using(var run=Registry.CurrentUser.CreateSubKey(RunPath)){if(enabled)run.SetValue(Name,command,RegistryValueKind.String);else run.DeleteValue(Name,false);run.DeleteValue(legacy,false);run.Flush();}using(var approval=Registry.CurrentUser.OpenSubKey(ApprovalPath,true)){if(approval!=null){approval.DeleteValue(Name,false);approval.DeleteValue(legacy,false);}}if(Enabled!=enabled)throw new IOException("Windows did not retain the startup setting.");}
 }
}
