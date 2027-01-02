using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
namespace MacroDeck {
 public class LayoutWizard:Form,IMessageFilter {
  readonly RawKeyboard input;public readonly LayoutRecorder Recorder=new LayoutRecorder();public PadLayout Result;bool recording,cleaned;
  TextBox name;Label feedback,device;PadView preview;Button start,finish,undo,newRow,skip,addFn;
  public LayoutWizard(RawKeyboard keyboard,string initialName){
   input=keyboard;RoundWindow.Attach(this);Text="Record a custom layout";BackColor=Theme.Bg;ForeColor=Theme.Text;Font=Theme.Font(9);AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;ClientSize=new Size(700,540);MinimumSize=new Size(716,579);try{Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);}catch{}StartPosition=FormStartPosition.CenterParent;
   Controls.Add(Theme.Label("Create your layout",24,16,650,36,19,Theme.Text));
   Controls.Add(Theme.Label("Record left to right. Double press: new row. Triple press: wide key.\nRepeat a key below itself for a tall key. Add Fn manually; it cannot be mapped.",24,58,650,44,9,Theme.Muted));
   Controls.Add(Theme.Label("DEVICE NAME",24,110,450,20,8,Theme.Muted));name=Theme.TextBox(24,132,440);name.MaxLength=40;name.Text=initialName;name.AccessibleName="Device name";Controls.Add(name);
   start=Theme.Button("Start recording",480,128,196,true);start.Click+=delegate{Start();preview.Focus();};Controls.Add(start);
   device=Theme.Label("No device selected yet",24,172,650,24,9,Theme.Green);Controls.Add(device);
   newRow=Theme.Button("New row",24,207,116,false);newRow.Enabled=false;newRow.Click+=delegate{Recorder.NewRow();Render();};Controls.Add(newRow);
   skip=Theme.Button("Skip space",152,207,126,false);skip.Enabled=false;skip.Click+=delegate{Recorder.Skip();Render();};Controls.Add(skip);
   undo=Theme.DeleteButton("Undo",546,207,130);undo.Enabled=false;undo.Click+=delegate{Recorder.Undo();Render();};Controls.Add(undo);
   addFn=Theme.Button("Add Fn",290,207,116,false);addFn.Enabled=false;addFn.Click+=delegate{Recorder.AddFn();Render();};Controls.Add(addFn);
   preview=new PadView{Location=new Point(24,255),Size=new Size(652,175),Anchor=AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Top|AnchorStyles.Bottom};Controls.Add(preview);
   feedback=Theme.Label("Enter a name, then click Start recording.",24,437,652,32,10,Theme.Text);feedback.Anchor=AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Bottom;Controls.Add(feedback);
   var cancel=Theme.Button("Cancel",380,479,136,false);cancel.Anchor=AnchorStyles.Bottom|AnchorStyles.Right;cancel.Click+=delegate{DialogResult=DialogResult.Cancel;Close();};Controls.Add(cancel);
   finish=Theme.Button("Finish layout",528,479,148,true);finish.Enabled=false;finish.Anchor=AnchorStyles.Bottom|AnchorStyles.Right;finish.Click+=delegate{Finish();};Controls.Add(finish);
   var note=Theme.Label("Click the name field anytime to edit it; capture pauses while you're typing there.",24,520,650,16,8,Theme.Muted);note.Anchor=AnchorStyles.Bottom|AnchorStyles.Left;Controls.Add(note);
   if(input!=null){input.Pressed+=OnPress;input.DevicesChanged+=OnDevicesChanged;}Application.AddMessageFilter(this);
  }
  public void Start(){Recorder.Reset();recording=true;start.Text="Restart recording";newRow.Enabled=skip.Enabled=addFn.Enabled=true;Render();}
  void OnPress(string path,PadKey key){if(!recording||!Visible||Form.ActiveForm!=this||name.ContainsFocus)return;Recorder.Press(path,key);Render();}
  bool Connected(){return input==null||input.ConnectedPaths().Any(p=>DeviceIdentity.Same(p,Recorder.DevicePath));}
  void OnDevicesChanged(){if(!recording||Recorder.DevicePath.Length==0)return;try{if(!Connected()){feedback.Text="Device disconnected. Reconnect it, or restart to select another.";finish.Enabled=false;}else Render();}catch{feedback.Text="Could not check the device. Reconnect and try again.";finish.Enabled=false;}}
  public void Render(){
   var l=Recorder.Rows.Count>0?new PadLayout{Id="recording",Rows=Recorder.Rows}:null;preview.SetLayout(l,null);
   int keys=l==null?0:l.Keys.Count;device.Text=Recorder.DevicePath.Length==0?"Waiting for your pad…":RawKeyboard.Describe(Recorder.DevicePath)+"  ·  "+keys+" keys";
   feedback.Text=Recorder.Message;finish.Enabled=keys>0;undo.Enabled=recording&&Recorder.Rows.Count>0;
  }
  void Finish(){try{if(!Connected()){feedback.Text="Reconnect the selected pad before finishing.";return;}Result=Recorder.Finish(name.Text);recording=false;DialogResult=DialogResult.OK;Close();}catch(Exception ex){feedback.Text=ex.Message;}}
  public bool PreFilterMessage(ref Message m){return recording&&Form.ActiveForm==this&&!name.ContainsFocus&&m.Msg>=0x100&&m.Msg<=0x109;}
  protected override void Dispose(bool disposing){if(disposing&&!cleaned){cleaned=true;Application.RemoveMessageFilter(this);if(input!=null){input.Pressed-=OnPress;input.DevicesChanged-=OnDevicesChanged;}}base.Dispose(disposing);}
 }
}
