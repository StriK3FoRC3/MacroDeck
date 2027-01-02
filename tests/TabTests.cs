using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
namespace MacroDeck {
 // The title bar tabs: widths, the slide on a change of page, narrow windows, the selected outline and dragging them
 // into a new order. Called from UiTests.Run.
 public static class TabTests {
  static void Check(bool ok,string message){if(!ok)throw new Exception("Tabs: "+message);}
  static TabStrip Strip(Control form){return SwitchBench.Descendants(form).OfType<TabStrip>().Single();}
  static Button Named(Control form,string accessibleName){return SwitchBench.Descendants(form).OfType<Button>().Single(b=>b.AccessibleName==accessibleName);}
  static TabButton[] Devices(Control form){return SwitchBench.DeviceTabs(form).Cast<TabButton>().ToArray();}
  static TabButton Titled(Control form,string text){return SwitchBench.Descendants(form).OfType<TabButton>().Single(b=>b.Text==text);}
  static string Widths(TabStrip strip){return string.Join(",",strip.Row().Select(t=>t.Width.ToString()).ToArray());}

  // Returns the measured times for the result file. Pictures are saved beside the executable.
  public static string Run(){
   CheckWidths();
   CheckLetters();
   CheckNarrowLabel();
   Exception failure=null;
   ThreadExceptionEventHandler catcher=delegate(object sender,ThreadExceptionEventArgs e){if(failure==null)failure=e.Exception;};
   Application.ThreadException+=catcher;
   string output=Store.Folder,temp=Path.Combine(output,"tab-test-"+Guid.NewGuid().ToString("N"));
   Directory.CreateDirectory(temp);
   try{
    Store.Folder=temp;
    string times=CheckTabs(output);
    CheckNarrow(output);
    times+="\r\n"+CheckDrag(output);
    CheckLoadedOrder();
    CheckRefusedOrder();
    CheckReplacedLayout();
    if(failure!=null)throw new Exception("Tabs: error on the message loop",failure);
    return times;
   }finally{
    Application.ThreadException-=catcher;
    Store.Folder=output;
    Directory.Delete(temp,true);
   }
  }

  static void Same(int[] actual,int[] expected,string what){
   Check(actual.SequenceEqual(expected),what+": "+string.Join(",",actual.Select(v=>v.ToString()).ToArray()));
  }
  static void CheckWidths(){
   int[] collapsed={44,44,58,60},expanded={110,100,190,150};
   Same(TabStrip.Widths(collapsed,expanded,2,1000),new[]{44,44,190,60},"Normal row");
   Same(TabStrip.Widths(collapsed,expanded,2,250),new[]{44,44,102,60},"Expanded tab shrinks first");
   Same(TabStrip.Widths(collapsed,expanded,2,206),new[]{44,44,58,60},"Expanded tab down to its collapsed width");
   Same(TabStrip.Widths(collapsed,expanded,2,200),new[]{44,44,58,54},"Widest collapsed tab shrinks next");
   Same(TabStrip.Widths(collapsed,expanded,2,180),new[]{40,40,58,40},"Collapsed tabs shrink evenly");
   Same(TabStrip.Widths(collapsed,expanded,2,60),new[]{30,30,30,30},"Never below the minimum");
   Same(TabStrip.Widths(collapsed,expanded,-1,1000),collapsed,"Nothing selected");
   Same(TabStrip.Widths(collapsed,expanded,-1,150),new[]{37,37,37,37},"Nothing selected, narrow");
   Check(collapsed.SequenceEqual(new[]{44,44,58,60}),"Input widths were changed");
  }
  static void CheckLetters(){
   Check(TabButton.FirstLetter("  work deck")=="W"&&TabButton.FirstLetter("(2nd) pad")=="2"&&TabButton.FirstLetter("")==""&&TabButton.FirstLetter("   ")==""&&TabButton.FirstLetter(null)=="","First letter");
  }

  // What a selected tab writes as it gets narrower: the name, the name with "...", then only its letter.
  static void CheckNarrowLabel(){
   using(var tab=new TabButton{Text="Studio macro pad",IconName="keyboard",ShowInitial=true,Accent=true}){
    Action<int,string,bool> at=delegate(int width,string text,bool shortened){
     tab.Width=width;
     using(Shot(tab)){}
     Check(tab.DrawnText==text&&tab.DrawnEllipsis==shortened,"Label at "+width+" px: '"+tab.DrawnText+"', shortened "+tab.DrawnEllipsis);
    };
    at(tab.ExpandedSize,"STUDIO MACRO PAD",false);
    at(tab.ExpandedSize-30,"STUDIO MACRO PAD",true);
    at(tab.CollapsedSize+4,"S",false);
    at(tab.CollapsedSize,"S",false);
    at(42,"S",false);
    at(TabStrip.MinimumTabWidth,"S",false);
    tab.Text="A very long layout name that can never fit into one tab";
    at(tab.ExpandedSize,tab.Text.ToUpperInvariant(),true);
   }
  }

  // A layout that was recorded again is a new object under the same id: its tab must use that one.
  static void CheckReplacedLayout(){
   var settings=SwitchBench.TwoLayouts();
   Store.Save(settings);
   using(var form=new MainForm(settings,false)){
    form.Show();
    SwitchBench.Pump(200);
    var devices=Devices(form);
    var replaced=Store.Json.Deserialize<PadLayout>(Store.Json.Serialize(settings.Layouts[1]));
    replaced.SelectedProfileName="Gaming";
    settings.Layouts[1]=replaced;
    settings.Profiles.Add(new Profile{Name="Gaming",LayoutId=replaced.Id,Keys=replaced.Keys.Select(k=>new Binding()).ToList()});
    devices[1].PerformClick();
    PumpToRest(Strip(form));
    Check(settings.Profiles[settings.ActiveProfile].Name=="Gaming","Tab click used the replaced layout: profile "+settings.Profiles[settings.ActiveProfile].Name);
    form.Close();
   }
  }

  // Three layouts: the sample, a large one and an empty page.
  static Settings ThreeLayouts(){
   var settings=SwitchBench.TwoLayouts();
   Add(settings,"work deck");
   Store.Validate(settings);
   return settings;
  }
  static void Add(Settings settings,string name){
   var layout=new PadLayout{Name=name,IsDraft=true};
   settings.Layouts.Add(layout);
   settings.Profiles.Add(new Profile{Name="Default",LayoutId=layout.Id});
  }

  static void PumpToRest(TabStrip strip){
   var watch=Stopwatch.StartNew();
   do{Application.DoEvents();Thread.Sleep(1);}while(strip.Animating&&watch.ElapsedMilliseconds<2000);
   Check(!strip.Animating,"Animation never ended");
  }
  // The width the tab font really needs, measured on the screen.
  static int TextWidth(TabButton tab,string text){
   using(var screen=Graphics.FromHwnd(IntPtr.Zero))
   using(var font=new Font(tab.Font.FontFamily,tab.Font.Size*1.15f,tab.Font.Style,tab.Font.Unit))
    return TextRenderer.MeasureText(screen,text,font,new Size(10000,100),TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine).Width;
  }
  // Order, no gaps or overlaps, and the add button right after the last tab.
  static void CheckRow(Control form,TabStrip strip){
   var row=strip.Row();
   Check(row[0].Text=="Settings"&&row[0].Left==0,"Settings is not first");
   int left=0;
   foreach(var tab in row){
    Check(tab.Parent==strip&&tab.Visible&&tab.Left==left&&tab.Top==0&&tab.Height==36,"Tab out of place: "+tab.Text+" "+tab.Bounds+" in "+Widths(strip));
    left=tab.Right;
   }
   var add=Named(form,"Add device page");
   Check(add.Parent==strip&&add.Visible&&add.Left==left&&add.Right<=strip.Width,"Add button not after the last tab: "+add.Bounds);
   // The keyboard goes through the row as it is shown and reaches the add button last.
   int stop=-1;
   foreach(var control in row.Cast<Control>().Concat(new[]{add})){
    Check(control.TabIndex>stop,"Keyboard order at "+control.Text+": "+control.TabIndex);
    stop=control.TabIndex;
   }
   Check(strip.GetNextControl(null,true)==row[0],"Settings is not the first keyboard stop");
  }
  static void CheckRest(Control form,TabStrip strip,TabButton selected){
   Check(!strip.Animating,"Still moving");
   CheckRow(form,strip);
   Check(strip.Selected==selected,"Wrong tab selected");
   foreach(var tab in strip.Row()){
    Check(tab.Accent==(tab==selected),"Accent flag of "+tab.Text);
    if(tab==selected)Check(tab.Width==tab.ExpandedSize&&tab.Width==Math.Min(240,38+TextWidth(tab,tab.Text.ToUpperInvariant())+14),"Selected tab too narrow for "+tab.Text+": "+tab.Width);
    else Check(tab.Width==tab.CollapsedSize,"Collapsed width of "+tab.Text+": "+tab.Width);
   }
  }

  static string CheckTabs(string output){
   var settings=ThreeLayouts();
   Store.Save(settings);
   using(var form=new MainForm(settings,false)){
    form.Show();
    Application.DoEvents();
    var strip=Strip(form);
    Check(!strip.Animating,"Animation at startup");
    SwitchBench.Pump(200);
    Check(form.ActiveControl!=Named(form,"Add device page"),"The add button has the startup focus");
    var devices=Devices(form);
    var macros=Titled(form,"Macros");
    var home=Titled(form,"Settings");
    Check(devices.Length==3&&strip.Movable.SequenceEqual(new[]{macros}.Concat(devices))&&devices.Select(t=>t.Text).SequenceEqual(settings.Layouts.Select(l=>l.Name)),"Movable tabs or their order");
    CheckRest(form,strip,devices[0]);
    Check(home.CollapsedSize==44&&macros.Width==44,"Icon only tabs are not 44 wide");
    Check(devices[2].Width==38+TextWidth(devices[2],"W")+12,"Device tab with a letter: "+devices[2].Width);
    Save(form,output,"tabs-preview.png");
    CheckPainting(strip,devices[0],devices[1],home);
    Zoom(form,strip,output);
    CheckTips(form,strip,output);

    // The slide, sampled halfway.
    TabButton from=devices[0],to=devices[1];
    int runs=strip.LayoutRuns;
    var call=Stopwatch.StartNew();
    to.PerformClick();
    double clickTime=call.Elapsed.TotalMilliseconds;
    var watch=Stopwatch.StartNew();
    Check(strip.Animating,"A click did not start the animation");
    Check(strip.LayoutRuns==runs+1,"Device tab click laid the tabs out "+(strip.LayoutRuns-runs)+" times");
    int startWidth=to.Width;
    double firstFrame=0;
    while(watch.ElapsedMilliseconds<125){
     Application.DoEvents();
     if(firstFrame==0&&to.Width!=startWidth)firstFrame=watch.Elapsed.TotalMilliseconds;
     Thread.Sleep(1);
    }
    double sampled=watch.Elapsed.TotalMilliseconds;
    Check(to.Width>to.CollapsedSize&&to.Width<to.ExpandedSize,"Growing tab at "+sampled+" ms: "+to.Width);
    Check(from.Width>from.CollapsedSize&&from.Width<from.ExpandedSize,"Shrinking tab at "+sampled+" ms: "+from.Width);
    CheckRow(form,strip);
    while(strip.Animating&&watch.ElapsedMilliseconds<1000){Application.DoEvents();Thread.Sleep(1);}
    double duration=watch.Elapsed.TotalMilliseconds;
    Check(duration>=230&&duration<=330,"Animation took "+duration+" ms");
    CheckRest(form,strip,to);

    // The selected tab again: nothing moves.
    to.PerformClick();
    Check(!strip.Animating,"Animation without a change of tab");
    CheckRest(form,strip,to);

    // A picture in the middle, then another click before the end: it starts from the present widths.
    from.PerformClick();
    SwitchBench.Pump(50);
    Save(form,output,"tabs-preview-mid.png");
    Check(strip.Animating,"Picture taken too late");
    string present=Widths(strip);
    runs=strip.LayoutRuns;
    home.PerformClick();
    Check(strip.LayoutRuns==runs+1,"Settings click laid the tabs out "+(strip.LayoutRuns-runs)+" times");
    Check(strip.Animating&&Widths(strip)==present,"Second click made the tabs jump: "+present+" to "+Widths(strip));
    PumpToRest(strip);
    CheckRest(form,strip,home);
    Save(form,output,"tabs-preview-settings.png");
    macros.PerformClick();
    Check(strip.Animating,"No animation to Macros");
    PumpToRest(strip);
    CheckRest(form,strip,macros);

    // Everything else snaps.
    devices[0].PerformClick();
    PumpToRest(strip);
    var size=form.ClientSize;
    form.ClientSize=new Size(760,470);
    Check(!strip.Animating,"Animation on resize");
    CheckRest(form,strip,devices[0]);
    form.ClientSize=size;

    var refresh=typeof(MainForm).GetMethod("RefreshAll",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
    settings.Layouts[0].Name="A very long layout name that can never fit into one tab";
    refresh.Invoke(form,null);
    Check(!strip.Animating&&devices[0].Width==240,"Long name: "+devices[0].Width);
    CheckRest(form,strip,devices[0]);
    Save(form,output,"tabs-preview-long.png");
    settings.Layouts[0].Name="Pad";
    refresh.Invoke(form,null);
    Check(!strip.Animating,"Animation on rename");
    CheckRest(form,strip,devices[0]);

    Named(form,"Add device page").PerformClick();
    Check(!strip.Animating,"Animation on add");
    var added=Devices(form).Last();
    Check(Devices(form).Length==4&&strip.Movable.Last()==added,"New tab missing or out of order");
    CheckRest(form,strip,added);
    string id=(string)added.Tag;
    settings.Profiles.RemoveAll(p=>p.LayoutId==id);
    settings.Layouts.RemoveAll(l=>l.Id==id);
    settings.ActiveProfile=0;
    refresh.Invoke(form,null);
    Check(!strip.Animating&&added.IsDisposed&&Devices(form).Length==3&&strip.Movable.Count==4,"Tab of a removed layout stayed");
    CheckRest(form,strip,devices[0]);

    var enable=SwitchBench.Descendants(form).OfType<ToggleSwitch>().Single(t=>t.Text=="Enable macros");
    home.PerformClick();
    PumpToRest(strip);
    enable.Checked=false;
    Check(!macros.Visible&&!strip.Animating&&strip.Row().Count==4&&devices[0].Left==home.Right,"Macros tab not taken out of the row");
    CheckRest(form,strip,home);
    enable.Checked=true;
    Check(macros.Visible&&devices[0].Left==macros.Right,"Macros tab did not come back");
    CheckRest(form,strip,home);
    form.Close();
    return string.Format(CultureInfo.InvariantCulture,"Tab animation: {0:0} ms after a {1:0} ms click, first changed frame at {2:0} ms, sampled at {3:0} ms.",duration,clickTime,firstFrame,sampled);
   }
  }

  static void CheckNarrow(string output){
   var settings=ThreeLayouts();
   foreach(var name in new[]{"Gaming","Editing","Numpad","Stream","Macro board"})Add(settings,name);
   Store.Validate(settings);
   Store.Save(settings);
   using(var form=new MainForm(settings,false)){
    form.Show();
    form.ClientSize=form.MinimumSize;
    SwitchBench.Pump(200);
    var strip=Strip(form);
    var devices=Devices(form);
    var minimize=SwitchBench.Descendants(form).OfType<Button>().Single(b=>b.Text=="Minimize");
    var add=Named(form,"Add device page");
    Check(devices.Length==8&&minimize.Parent==strip.Parent,"Eight layouts expected");
    Action fits=delegate{
     CheckRow(form,strip);
     Check(strip.Right<=minimize.Left&&strip.Left+add.Right<=minimize.Left,"Row runs under the window buttons: "+(strip.Left+add.Right)+" > "+minimize.Left);
     Check(strip.Row().All(t=>t.Width>=TabStrip.MinimumTabWidth),"Tab below the minimum: "+Widths(strip));
     foreach(var tab in devices.Where(t=>!t.Accent)){
      using(Shot(tab)){}
      Check(tab.DrawnText==TabButton.FirstLetter(tab.Text),"No letter on "+tab.Text+" at "+tab.Width+" px");
     }
    };
    fits();
    Save(form,output,"tabs-preview-narrow.png");
    devices[7].PerformClick();
    PumpToRest(strip);
    fits();
    Titled(form,"Settings").PerformClick();
    PumpToRest(strip);
    fits();
    form.Close();
   }
  }

  // The mouse, as the tab sees it: pressed Grab pixels into the tab, moved until its left edge would be at "left".
  const int Grab=10;
  static void Mouse(TabButton tab,string handler,int x){
   typeof(Control).GetMethod(handler,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(tab,new object[]{new MouseEventArgs(MouseButtons.Left,1,x,18,0)});
  }
  static void Press(TabButton tab){Mouse(tab,"OnMouseDown",Grab);}
  static void MoveTo(TabButton tab,int left){Mouse(tab,"OnMouseMove",left+Grab-tab.Left);}
  static void Release(TabButton tab){Mouse(tab,"OnMouseUp",Grab);}
  // The second move finds the pointer on the tab that followed it, as in a real drag, so a release there could click.
  static void Drag(TabStrip strip,TabButton tab,int left){
   Press(tab);
   MoveTo(tab,left);
   MoveTo(tab,tab.Left);
   Release(tab);
   PumpToRest(strip);
  }
  static void Order(TabStrip strip,string what,params TabButton[] expected){
   Check(strip.Row().SequenceEqual(expected),what+": "+string.Join("|",strip.Row().Select(t=>t.Text).ToArray()));
  }
  static string Ids(Settings settings){return string.Join(",",settings.Layouts.Select(l=>l.Id).ToArray());}
  static string Ids(params TabButton[] tabs){return string.Join(",",tabs.Select(t=>(string)t.Tag).ToArray());}
  // The layout ids in the stored tab order; layouts that are not listed there come last.
  static string Stored(Settings settings){
   var order=settings.TabOrder??new List<string>();
   return string.Join(",",settings.Layouts.Select(l=>l.Id).OrderBy(id=>order.Contains(id)?order.IndexOf(id):int.MaxValue).ToArray());
  }
  // A valid row with one tab per layout in the stored order, and Macros at its stored place.
  static void CheckInStep(Control form,TabStrip strip,Settings settings){
   CheckRow(form,strip);
   Check(Ids(Devices(form))==Stored(settings)&&Ids(strip.Row().Where(t=>t.IconName=="keyboard").ToArray())==Stored(settings),"Device tabs are not in the stored order");
   var macros=Titled(form,"Macros");
   int at=Math.Max(0,Math.Min(settings.Layouts.Count,settings.MacroTabIndex));
   Check(strip.Movable.Count==settings.Layouts.Count+1&&strip.Movable.IndexOf(macros)==at,"Macros tab at "+strip.Movable.IndexOf(macros)+" instead of "+at);
   Check(!macros.InRow||strip.Row()[at+1]==macros,"Macros tab not shown at its place");
  }

  static string CheckDrag(string output){
   var settings=ThreeLayouts();
   Store.Save(settings);
   double slide;
   using(var form=new MainForm(settings,false)){
    form.TopMost=true;
    form.Show();
    SwitchBench.Pump(200);
    var strip=Strip(form);
    var devices=Devices(form);
    TabButton home=Titled(form,"Settings"),macros=Titled(form,"Macros"),a=devices[0],b=devices[1],c=devices[2];
    string active=Layouts.Current(settings).Id,created=Ids(settings);
    int clicks=0;
    foreach(var tab in strip.Row())tab.Click+=delegate{clicks++;};

    // Pressed and released with hardly any movement: a click.
    Press(b);
    MoveTo(b,b.Left+TabStrip.DragDistance);
    Check(!strip.Dragging,"A drag within the dead zone");
    Release(b);
    Check(clicks==1&&strip.Selected==b,"Press and release did not select the tab, clicks "+clicks);
    PumpToRest(strip);
    a.PerformClick();
    PumpToRest(strip);
    clicks=0;

    // The second device tab in front of the first.
    int front=a.Left,wide=a.Width,narrow=b.Width;
    Press(b);
    MoveTo(b,front);
    var watch=Stopwatch.StartNew();
    Check(strip.Dragging&&strip.Animating&&b.Left==front&&strip.Controls.GetChildIndex(b)==0,"Dragged tab does not follow the mouse on top");
    PumpToRest(strip);
    slide=watch.Elapsed.TotalMilliseconds;
    Check(slide>=130&&slide<=250,"Slide took "+slide+" ms");
    Check(strip.Dragging&&a.Left==front+narrow&&a.Width==wide&&b.Width==narrow&&b.Left==front,"The other tab did not make way: "+a.Bounds+" "+b.Bounds);
    MoveTo(b,front);
    Release(b);
    Check(!strip.Dragging&&clicks==0&&strip.Selected==a,"A drag clicked, or changed the selected tab");
    PumpToRest(strip);
    Order(strip,"Second device tab to the front",home,macros,b,a,c);
    CheckRest(form,strip,a);
    CheckInStep(form,strip,settings);
    Check(Stored(settings)==Ids(b,a,c)&&Stored(Store.Load())==Ids(b,a,c),"New tab order not in the settings file");
    // The layouts keep their order: it decides which of two layouts on one pad is run.
    Check(Ids(settings)==created&&Ids(Store.Load())==created,"Dragging a tab re-sorted the layouts");
    Check(Layouts.Current(settings).Id==active&&Layouts.Current(Store.Load()).Id==active&&settings.MacroTabIndex==0,"Dragging changed the active layout or moved Macros");
    Check(Devices(form).SequenceEqual(new[]{b,a,c})&&strip.Controls.GetChildIndex(strip.Controls.OfType<Button>().Single(t=>t.AccessibleName=="Add device page"))==0,"Child order not restored");

    // Dragged, but back in its own place when released: nothing is saved.
    string file=File.ReadAllText(Store.FilePath);
    var written=File.GetLastWriteTimeUtc(Store.FilePath);
    Drag(strip,c,c.Left-8);
    Check(clicks==0&&strip.Selected==a&&File.ReadAllText(Store.FilePath)==file&&File.GetLastWriteTimeUtc(Store.FilePath)==written,"A drag without a new order saved or clicked");
    Order(strip,"Short drag",home,macros,b,a,c);

    // Settings stays where it is.
    Press(home);
    MoveTo(home,300);
    Check(!strip.Dragging&&home.Left==0,"The Settings tab was dragged");
    Mouse(home,"OnMouseUp",300);
    PumpToRest(strip);
    Order(strip,"Settings dragged",home,macros,b,a,c);
    Check(File.ReadAllText(Store.FilePath)==file,"Dragging Settings saved");

    // Far to the left ends behind Settings, far to the right ends in the last place.
    Press(c);
    MoveTo(c,-500);
    Check(c.Left==home.Right,"Left limit: "+c.Left);
    Release(c);
    PumpToRest(strip);
    Order(strip,"Device tab to the far left",home,c,macros,b,a);
    CheckInStep(form,strip,settings);
    Check(settings.MacroTabIndex==1&&Store.Load().MacroTabIndex==1,"Macros position after a device tab passed it");
    int end=strip.Row().Last().Right;
    Press(c);
    MoveTo(c,5000);
    Check(c.Right==end,"Right limit: "+c.Right+" instead of "+end);
    Release(c);
    PumpToRest(strip);
    Order(strip,"Device tab to the far right",home,macros,b,a,c);

    // Macros behind the last device tab.
    Drag(strip,macros,5000);
    Order(strip,"Macros to the end",home,b,a,c,macros);
    Check(clicks==0&&settings.MacroTabIndex==settings.Layouts.Count&&Store.Load().MacroTabIndex==3,"Macros position not saved: "+settings.MacroTabIndex);
    CheckRest(form,strip,a);
    CheckInStep(form,strip,settings);
    form.Close();
   }

   // A new window built from the file shows the same order.
   var loaded=Store.Load();
   using(var form=new MainForm(loaded,false)){
    form.TopMost=true;
    form.Show();
    SwitchBench.Pump(200);
    var strip=Strip(form);
    var devices=Devices(form);
    TabButton home=Titled(form,"Settings"),macros=Titled(form,"Macros"),a=devices[0],b=devices[1],c=devices[2];
    Order(strip,"Order after a restart",home,a,b,c,macros);
    CheckInStep(form,strip,loaded);
    int clicks=0;
    foreach(var tab in strip.Row())tab.Click+=delegate{clicks++;};

    // The wide selected tab gets into a place between narrow ones.
    var selected=strip.Selected;
    Check(selected==b&&b.Width>c.Width,"The second tab should be the selected one");
    Drag(strip,selected,selected.Left+c.Width);
    Order(strip,"Wide tab one place to the right",home,a,c,b,macros);
    Drag(strip,b,b.Left-c.Width);
    Order(strip,"Wide tab one place back",home,a,b,c,macros);
    Check(clicks==0,"A drag clicked");

    // Escape, then the loss of the mouse capture: the old order, and nothing saved.
    string file=File.ReadAllText(Store.FilePath),ids=Ids(loaded);
    Press(c);
    MoveTo(c,-500);
    PumpToRest(strip);
    var escape=Message.Create(c.Handle,0x100,new IntPtr((int)Keys.Escape),IntPtr.Zero);
    Check(Application.FilterMessage(ref escape)&&!strip.Dragging,"Escape did not cancel the drag");
    MoveTo(c,-500);
    Mouse(c,"OnMouseMove",Grab);
    Check(!strip.Dragging,"The cancelled drag started again");
    Release(c);
    PumpToRest(strip);
    Check(clicks==0&&strip.Selected==b,"The release after Escape clicked");
    Order(strip,"After Escape",home,a,b,c,macros);
    CheckRest(form,strip,b);
    Press(c);
    c.Capture=true;
    MoveTo(c,-500);
    Check(strip.Dragging,"No drag before the capture loss");
    c.Capture=false;
    Check(!strip.Dragging,"Losing the capture did not cancel the drag");
    PumpToRest(strip);
    Order(strip,"After capture loss",home,a,b,c,macros);
    CheckRest(form,strip,b);
    Check(File.ReadAllText(Store.FilePath)==file&&Ids(loaded)==ids&&loaded.MacroTabIndex==3&&clicks==0,"A cancelled drag changed the settings");
    c.PerformClick();
    Check(clicks==1&&strip.Selected==c,"PerformClick after a drag");
    PumpToRest(strip);
    b.PerformClick();
    PumpToRest(strip);

    // The picture: Macros between two device tabs.
    Drag(strip,macros,a.Right);
    Order(strip,"Macros between the device tabs",home,a,macros,b,c);
    Check(loaded.MacroTabIndex==1&&Store.Load().MacroTabIndex==1,"Macros position between the devices not saved");
    CheckRest(form,strip,b);
    Save(form,output,"tabs-preview-reordered.png");

    // The row stays right with a changed order: rename, add, macros off and on, remove, resize.
    var refresh=typeof(MainForm).GetMethod("RefreshAll",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
    var delete=typeof(MainForm).GetMethod("DeleteCurrentLayout",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
    Drag(strip,c,-500);
    Order(strip,"Last device tab to the front",home,c,a,macros,b);
    loaded.Layouts.Single(l=>l.Id==(string)c.Tag).Name="Renamed";
    refresh.Invoke(form,null);
    CheckRest(form,strip,b);
    CheckInStep(form,strip,loaded);
    Check(c.Text=="Renamed","Rename went to the wrong tab");

    Named(form,"Add device page").PerformClick();
    var added=Devices(form).Last();
    Order(strip,"Add",home,c,a,macros,b,added);
    CheckRest(form,strip,added);
    CheckInStep(form,strip,loaded);

    var enable=SwitchBench.Descendants(form).OfType<ToggleSwitch>().Single(t=>t.Text=="Enable macros");
    home.PerformClick();
    PumpToRest(strip);
    enable.Checked=false;
    Order(strip,"Macros off",home,c,a,b,added);
    CheckInStep(form,strip,loaded);
    Drag(strip,added,-500);
    Order(strip,"Drag with macros off",home,added,c,a,b);
    Check(loaded.MacroTabIndex==2&&Store.Load().MacroTabIndex==2&&Stored(Store.Load())==Ids(added,c,a,b),"Position of the hidden Macros tab lost");
    CheckInStep(form,strip,loaded);
    enable.Checked=true;
    Order(strip,"Macros on again",home,added,c,macros,a,b);
    CheckRest(form,strip,home);
    CheckInStep(form,strip,loaded);

    // Removing a layout in front of Macros, then one behind it.
    added.PerformClick();
    PumpToRest(strip);
    string removed=(string)added.Tag;
    delete.Invoke(form,null);
    Check(!loaded.TabOrder.Contains(removed),"A removed layout stayed in the tab order");
    Check(added.IsDisposed&&loaded.MacroTabIndex==1&&Store.Load().MacroTabIndex==1,"Macros position after removing a layout in front of it: "+loaded.MacroTabIndex);
    Order(strip,"Remove in front of Macros",home,c,macros,a,b);
    CheckInStep(form,strip,loaded);
    b.PerformClick();
    PumpToRest(strip);
    delete.Invoke(form,null);
    Check(b.IsDisposed&&loaded.MacroTabIndex==1,"Macros position after removing a layout behind it");
    Order(strip,"Remove behind Macros",home,c,macros,a);
    CheckInStep(form,strip,loaded);

    var size=form.ClientSize;
    form.ClientSize=form.MinimumSize;
    CheckInStep(form,strip,loaded);
    form.ClientSize=size;
    CheckInStep(form,strip,loaded);

    // A stored position beyond the layouts is only clamped where it is used.
    loaded.MacroTabIndex=99;
    refresh.Invoke(form,null);
    Order(strip,"Position 99",home,c,a,macros);
    loaded.MacroTabIndex=-5;
    refresh.Invoke(form,null);
    Order(strip,"Position -5",home,macros,c,a);
    form.Close();
   }
   return string.Format(CultureInfo.InvariantCulture,"Tab drag: the others made way in {0:0} ms.",slide);
  }

  // A bad or missing Macros position in the settings file.
  static void CheckLoadedOrder(){
   var settings=ThreeLayouts();
   Check(settings.MacroTabIndex==0,"Macros is not first by default");
   Store.Save(settings);
   string json=File.ReadAllText(Store.FilePath);
   var property=new System.Text.RegularExpressions.Regex("\"MacroTabIndex\":-?\\d+,");
   Check(property.IsMatch(json),"MacroTabIndex is not saved");
   foreach(var stored in new[]{"\"MacroTabIndex\":99,","\"MacroTabIndex\":-5,",""}){
    File.WriteAllText(Store.FilePath,property.Replace(json,stored));
    var loaded=Store.Load();
    int expected=stored.Contains("99")?3:0;
    Check(loaded.MacroTabIndex==expected,"Loaded "+stored+" as "+loaded.MacroTabIndex);
    using(var form=new MainForm(loaded,false)){
     form.Show();
     Application.DoEvents();
     var strip=Strip(form);
     CheckInStep(form,strip,loaded);
     Check(strip.Row()[expected+1].Text=="Macros","Order shown for "+stored);
     form.Close();
    }
   }
   // A stored tab order with an unknown id, then none at all as in a file of an older version.
   var tabOrder=new System.Text.RegularExpressions.Regex("\"TabOrder\":(\\[[^\\]]*\\]|null),");
   Check(tabOrder.IsMatch(json),"TabOrder is not saved");
   var ids=settings.Layouts.Select(l=>l.Id).ToArray();
   foreach(var stored in new[]{"\"TabOrder\":[\"gone\",\""+ids[2]+"\",\""+ids[0]+"\"],","\"TabOrder\":null,",""}){
    File.WriteAllText(Store.FilePath,tabOrder.Replace(json,stored));
    var loaded=Store.Load();
    using(var form=new MainForm(loaded,false)){
     form.Show();
     Application.DoEvents();
     CheckInStep(form,Strip(form),loaded);
     var expected=stored.Contains("gone")?new[]{ids[2],ids[0],ids[1]}:ids;
     Check(Ids(Devices(form))==string.Join(",",expected),"Order shown for "+stored);
     form.Close();
    }
   }
  }

  // A commit that fails puts the old order back. The strip alone, so no message about the failed save appears.
  static void CheckRefusedOrder(){
   using(var form=new Form{ClientSize=new Size(700,60),TopMost=true,StartPosition=FormStartPosition.CenterScreen}){
    var home=new TabButton{Text="Settings",IconName="settings",Accent=true};
    var add=new Button{Size=new Size(36,36),AccessibleName="Add device page"};
    TabButton a=new TabButton{Text="One",IconName="keyboard",ShowInitial=true},b=new TabButton{Text="Two",IconName="keyboard",ShowInitial=true},c=new TabButton{Text="Three",IconName="keyboard",ShowInitial=true};
    var asked=new List<string>();
    var strip=new TabStrip(home,add,delegate(IList<TabButton> order){asked.Add(string.Join("|",order.Select(t=>t.Text).ToArray()));return false;}){Width=700,Height=36};
    form.Controls.Add(strip);
    strip.SetMovable(new[]{a,b,c});
    form.Show();
    strip.LayoutTabs(false);
    Drag(strip,c,-500);
    Check(asked.Count==1&&asked[0]=="Three|One|Two","Commit was not asked once with the new order: "+string.Join(" / ",asked.ToArray()));
    Order(strip,"Refused order",home,a,b,c);
    Check(strip.Movable.SequenceEqual(new[]{a,b,c})&&strip.Controls.GetChildIndex(a)==2&&strip.Controls.GetChildIndex(c)==4,"Refused order kept in the strip");
    CheckRow(form,strip);

    // Laying the tabs out anew, or removing the dragged tab, drops the drag.
    Press(c);
    MoveTo(c,-500);
    strip.LayoutTabs(false);
    Check(!strip.Dragging&&!strip.Animating,"Drag survived a new layout");
    CheckRow(form,strip);
    Release(c);
    Press(c);
    MoveTo(c,-500);
    c.Dispose();
    Check(!strip.Dragging&&!strip.Animating,"Drag survived the removal of its tab");
    strip.LayoutTabs(false);
    Order(strip,"Dragged tab removed",home,a,b);
    CheckRow(form,strip);
    Check(asked.Count==1,"A dropped drag was committed");
    form.Close();
   }
  }

  static Bitmap Shot(Control control){
   var image=new Bitmap(control.Width,control.Height);
   control.DrawToBitmap(image,new Rectangle(0,0,image.Width,image.Height));
   return image;
  }
  static void Save(Control form,string folder,string name){
   using(var image=Shot(form))image.Save(Path.Combine(folder,name),ImageFormat.Png);
  }
  // The title bar up to the add button, three times as large with hard pixel edges.
  static void Zoom(Control form,TabStrip strip,string folder){
   var origin=form.PointToClient(strip.PointToScreen(Point.Empty));
   int width=origin.X+strip.Controls.Cast<Control>().Max(c=>c.Right)+16,height=56;
   using(var image=Shot(form))using(var zoom=new Bitmap(width*3,height*3)){
    using(var g=Graphics.FromImage(zoom)){
     g.InterpolationMode=InterpolationMode.NearestNeighbor;
     g.PixelOffsetMode=PixelOffsetMode.Half;
     g.DrawImage(image,new Rectangle(0,0,zoom.Width,zoom.Height),new Rectangle(0,0,width,height),GraphicsUnit.Pixel);
    }
    zoom.Save(Path.Combine(folder,"tabs-zoom.png"),ImageFormat.Png);
   }
  }

  static bool IsAccent(Color c){return Math.Abs(c.R-Theme.Green.R)<40&&Math.Abs(c.G-Theme.Green.G)<40&&Math.Abs(c.B-Theme.Green.B)<40;}
  static int Count(Bitmap image,Rectangle area,Func<Color,bool> match){
   int count=0;
   for(int y=area.Top;y<area.Bottom;y++)for(int x=area.Left;x<area.Right;x++)if(match(image.GetPixel(x,y)))count++;
   return count;
  }
  static int Distance(Color a,Color b){return Math.Abs(a.R-b.R)+Math.Abs(a.G-b.G)+Math.Abs(a.B-b.B);}
  // One side edge of the selected outline, from just below the rounded corner down to the last outlined row.
  static void CheckFade(Bitmap image,int x,string side){
   int h=image.Height,last=int.MaxValue;
   Color start=image.GetPixel(x,7),middle=image.GetPixel(x,h/2);
   Check(Distance(start,Theme.Green)<Distance(start,Theme.Bg),side+" edge does not start in the accent colour");
   Check(Distance(middle,Theme.Bg)>0&&Distance(middle,Theme.Green)>Distance(start,Theme.Green),side+" edge does not fade half way down");
   for(int y=7;y<h-1;y++){
    int left=Distance(image.GetPixel(x,y),Theme.Bg);
    Check(left<=last,side+" edge does not fade evenly at row "+y);
    last=left;
   }
   for(int y=h*85/100;y<h-1;y++)Check(image.GetPixel(x,y).ToArgb()==Theme.Bg.ToArgb(),side+" edge still shows at row "+y);
  }
  static void CheckPainting(TabStrip strip,TabButton selected,TabButton other,TabButton home){
   using(var image=Shot(selected)){
    int w=image.Width,h=image.Height;
    Check(Count(image,new Rectangle(8,0,w-16,1),IsAccent)==w-16,"Top edge of the outline");
    // The side edges start in the accent colour and fade into the fill on the way down.
    CheckFade(image,0,"Left");
    CheckFade(image,w-1,"Right");
    for(int y=7;y<h-1;y++)Check(image.GetPixel(0,y).ToArgb()==image.GetPixel(w-1,y).ToArgb(),"Outline sides differ at row "+y);
    Check(Count(image,new Rectangle(0,h-1,w,1),IsAccent)==0,"The tab is not open at the bottom");
    Check(Count(image,new Rectangle(1,h-2,w-2,1),IsAccent)==0,"A line closes the bottom");
    Check(image.GetPixel(4,h-2).ToArgb()==Theme.Bg.ToArgb(),"Selected fill is not the page colour");
    Check(selected.Top+h-1+strip.Top>=strip.Parent.Height,"Tab does not reach the page");
   }
   foreach(var tab in new[]{other,home})
    using(var image=Shot(tab))Check(Count(image,new Rectangle(0,0,image.Width,image.Height),IsAccent)==0,"Accent on unselected tab "+tab.Text);
   Func<Bitmap,int,int> ink=delegate(Bitmap image,int left){
    Color fill=image.GetPixel(4,image.Height/2);
    return Count(image,new Rectangle(left,8,image.Width-1-left,image.Height-16),c=>Math.Abs(c.R-fill.R)+Math.Abs(c.G-fill.G)+Math.Abs(c.B-fill.B)>90);
   };
   using(var image=Shot(other))Check(ink(image,38)>4,"No letter beside the icon of a collapsed device tab");
   using(var image=Shot(home))Check(ink(image,34)==0,"Text on the collapsed Settings tab");
  }

  static void CheckTips(Control form,TabStrip strip,string output){
   Check(strip.Tip.OwnerDraw&&strip.Tip.InitialDelay==400,"Tooltip settings");
   foreach(var tab in strip.Row())Check(strip.Tip.GetToolTip(tab)==tab.Text,"Tooltip of "+tab.Text);
   var shown=strip.Row().Last();
   strip.Tip.Show(shown.Text,shown,0,40);
   SwitchBench.Pump(150);
   strip.Tip.Hide(shown);
   using(var font=Theme.Font(8.5f))using(var image=new Bitmap(120,24))using(var g=Graphics.FromImage(image)){
    TabStrip.PaintTip(g,new Rectangle(0,0,image.Width,image.Height),shown.Text,font);
    Check(image.GetPixel(0,0).ToArgb()==Theme.Line.ToArgb()&&image.GetPixel(2,2).ToArgb()==Theme.Panel.ToArgb(),"Tooltip colours");
    image.Save(Path.Combine(output,"tabs-tooltip.png"),ImageFormat.Png);
   }
  }
 }
}
