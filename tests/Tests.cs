using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Windows.Forms;

namespace KeyboardChatterBlocker
{
    internal static class Tests
    {
        private static int count;
        private static void Check(bool value, string name)
        {
            if (!value) throw new Exception("FAIL: " + name);
            count++;
            Console.WriteLine("PASS: " + name);
        }

        private static List<CalibrationSample> Trial(params double[] repeats)
        {
            var samples = new List<CalibrationSample>();
            for (int i = 0; i < 10; i++)
            {
                double start = 100 + i * 1000;
                samples.Add(new CalibrationSample { Press = start, Release = start + 20 });
                foreach (double gap in repeats) samples.Add(new CalibrationSample { Press = start + gap, Release = start + gap + 2 });
            }
            return samples;
        }

        [STAThread]
        public static int Main()
        {
            try
            {
                Program.NormalizeCulture();
                var clean = CalibrationAnalyzer.Analyze(Trial(), false);
                Check(clean.Success && clean.Threshold == 0, "Clean taps need no repeat window");
                var chatter = CalibrationAnalyzer.Analyze(Trial(40,80,120), false);
                Check(chatter.Success && chatter.Threshold == 144 && chatter.Taps==10, "Burst separation measures full chatter burst");
                foreach(double pace in new[]{180.0,350.0,730.0,1800.0,4000.0}) {
                    var taps=new List<CalibrationSample>();
                    for(int i=0;i<7;i++) {double t=100+i*pace; taps.Add(new CalibrationSample {Press=t,Release=t+10});taps.Add(new CalibrationSample {Press=t+12,Release=t+14});}
                    var r=CalibrationAnalyzer.Analyze(taps,false);
                    Check(r.Success && r.Taps==7 && r.Repeats==7 && r.Threshold==22,"Free tempo calibration at "+pace+" ms");
                }
                var missed=Trial(25);missed.RemoveRange(4,2);
                Check(CalibrationAnalyzer.Analyze(missed,false).Success,"Variable gaps and missed taps accepted");
                Check(!CalibrationAnalyzer.Analyze(Trial().Take(4).ToList(),false).Success,"Fewer than five distinct taps rejected");
                var pending=Trial();pending.Last().Release=-1;
                Check(!CalibrationAnalyzer.Analyze(pending,false).Success,"Unreleased key cannot apply a result");
                var longHolds=Trial();foreach(var t in longHolds)t.Release=t.Press+600;
                Check(CalibrationAnalyzer.Analyze(longHolds,true).Success,"Long deliberate tap durations accepted");
                var metrics=new ChatterMetrics();metrics.Record(Keys.A,20);
                Check(metrics.KeyCount==0,"Tracking disabled by default");metrics.SetEnabled(true);
                metrics.Record(Keys.H,11);metrics.Record(Keys.H,44);metrics.Record(Keys.A,82);
                var h=metrics.GetSummaries().Single(k=>k.Key==Keys.H);
                Check(h.Count==2 && h.Minimum==10 && h.Maximum==40 && h.Average==30,"Per-key metrics round timing before aggregation");
                Check(metrics.GetSummaries().Select(k=>k.Key).SequenceEqual(new[]{Keys.A,Keys.H}),"Summaries use alphabetical order rather than event order");
                Check(metrics.GetSummaries().Single(k=>k.Key==Keys.A).Count==1,"Per-key counts stay separate");
                h.Buckets[0]=999;Check(metrics.GetSummaries().Single(k=>k.Key==Keys.H).Buckets[0]==1,"Graph snapshots cannot mutate retained metrics");
                metrics.Record((Keys)int.MaxValue,30);Check(metrics.KeyCount==2,"Invalid key identities cannot grow the tracker");
                metrics.Clear();Check(metrics.KeyCount==0 && metrics.Enabled,"Clear removes all key summaries while preserving opt-in");
                metrics.Record(Keys.B,50);metrics.SetEnabled(false);
                Check(metrics.KeyCount==0 && metrics.GetSummaries().Length==0,"Disabling tracking removes all retained key identities and measurements");
                ulong metricTime=100000;
                var metricBlocker=new KeyBlocker(false){IsEnabled=true,GlobalChatterTimeLimit=100,TimeProvider=()=>metricTime};
                metricBlocker.Metrics.SetEnabled(true);
                metricBlocker.AllowKeyDown(Keys.A,false);metricTime+=10;metricBlocker.AllowKeyUp(Keys.A);
                metricTime+=20;metricBlocker.AllowKeyDown(Keys.A,false);metricTime++;metricBlocker.AllowKeyDown(Keys.A,false);
                metricBlocker.AllowKeyUp(Keys.A);metricBlocker.AllowKeyDown(Keys.B,false);
                Check(metricBlocker.Metrics.GetSummaries().Length==1 && metricBlocker.Metrics.GetSummaries()[0].Key==Keys.A && metricBlocker.Metrics.GetSummaries()[0].Count==1,"Only blocked repeat onset enters per-key statistics; accepted presses and held repeats do not");
                var session=new CalibrationSession();
                Check(!session.Capture(Keys.H,true,true,100),"Calibration ignores software-injected input");
                session.Capture(Keys.H,true,false,100);session.Capture(Keys.H,true,false,105);session.Capture(Keys.H,false,false,120);
                Check(session.Inputs[Keys.H].Samples.Count==1,"Held repeats do not become calibration taps");
                session.Clear();
                for(int i=0;i<300;i++) {session.Capture(Keys.A,true,false,i*650);session.Capture(Keys.A,false,false,i*650+20);}
                Check(session.Inputs[Keys.A].Samples.Count==CalibrationSession.SampleLimit && session.Analyze(Keys.A,false)==null,"Continuous clean tapping uses bounded rolling samples without applying zero");
                for(int i=300;i<306;i++) {
                    session.Capture(Keys.A,true,false,i*650);session.Capture(Keys.A,false,false,i*650+20);
                    session.Capture(Keys.A,true,false,i*650+40);session.Capture(Keys.A,false,false,i*650+42);
                }
                var lateChatter=session.Analyze(Keys.A,false);
                Check(lateChatter!=null && lateChatter.Threshold==50,"Chatter can be learned after hundreds of clean taps");
                session.MarkApplied(Keys.A,lateChatter.Threshold);
                Check(session.Inputs[Keys.A].Samples.Count==0,"Automatically learned filters immediately discard their individual samples");
                session.Clear();
                for(int i=0;i<6;i++) {
                    session.Capture(Keys.B,true,false,i*650);session.Capture(Keys.B,false,false,i*650+20);
                    if(i==2){session.Capture(Keys.B,true,false,i*650+40);session.Capture(Keys.B,false,false,i*650+42);}
                }
                Check(session.Analyze(Keys.B,false)==null,"One isolated rapid double tap does not automatically change a filter");
                session.Clear();Check(session.Inputs.Count==0,"Stopping calibration removes all key identities and raw samples");
                var mixedSession=new CalibrationSession();
                var random=new Random(4301);var allKeys=KeysHelper.GetKeyboardKeys().ToArray();
                bool allCaptured=true;
                for(int round=0;round<7;round++) {
                    int position=0;
                    foreach(var key in allKeys.OrderBy(k=>random.Next())) {
                        double t=round*100000+position++*100;
                        allCaptured &= mixedSession.Capture(key,true,false,t);
                        allCaptured &= mixedSession.Capture(key,false,false,t+2);
                        if(key==Keys.H || key==Keys.J) {
                            double gap=key==Keys.H?12:24;
                            allCaptured &= mixedSession.Capture(key,true,false,t+gap);
                            allCaptured &= mixedSession.Capture(key,false,false,t+gap+2);
                        }
                    }
                }
                Check(allCaptured && mixedSession.Inputs.Count==allKeys.Length,"Random-order calibration accepts every supported keyboard key");
                Check(mixedSession.Analyze(Keys.H,false)?.Threshold==22 && mixedSession.Analyze(Keys.J,false)?.Threshold==34,"Random whole-keyboard input produces separate chatter thresholds");
                Check(allKeys.Where(k=>k!=Keys.H && k!=Keys.J).All(k=>mixedSession.Inputs[k].Samples.Count==7 && mixedSession.Analyze(k,false)==null),"Unrelated random keys never borrow another key's chatter samples");
                mixedSession.Clear();mixedSession.Capture(Keys.LShiftKey,true,false,0);mixedSession.Capture(Keys.A,true,false,10);
                mixedSession.Capture(Keys.LShiftKey,true,false,15);mixedSession.Capture(Keys.A,false,false,20);
                Check(mixedSession.Inputs[Keys.LShiftKey].Down && !mixedSession.Inputs[Keys.A].Down && mixedSession.Inputs[Keys.LShiftKey].Samples.Count==1,"Overlapping keys and held modifiers keep independent press/release state");
                mixedSession.Capture(Keys.LShiftKey,false,false,30);
                var imported=MainBlockerForm.ParsePortableConfiguration("global_chatter: 123\nkey.H: 42\nmeasure_from: Release");
                Check(imported.GlobalChatterTimeLimit==123 && imported.KeysToChatterTime[Keys.H]==42,"Configuration transfer parses timings without live effects");
                bool invalid=false;try{MainBlockerForm.ParsePortableConfiguration("key.H: 4\nglobal_chatter: oops");}catch(FormatException){invalid=true;}
                Check(invalid,"Invalid import rejected before any live mutation");
                ulong now = 10000;
                var blocker = new KeyBlocker(false) { IsEnabled = true, GlobalChatterTimeLimit = 100, TimeProvider = () => now };
                Check(blocker.AllowKeyDown(Keys.H, false), "First press passes immediately");
                now += 10; blocker.AllowKeyUp(Keys.H);
                now += 30; Check(!blocker.AllowKeyDown(Keys.H, false), "Rapid duplicate blocked");
                now += 10; Check(!blocker.AllowKeyDown(Keys.H, false), "Typematic of blocked press stays blocked");
                blocker.AllowKeyUp(Keys.H);
                now = 10100; Check(blocker.AllowKeyDown(Keys.H, false), "Threshold boundary passes");
                now += 10; Check(blocker.AllowKeyDown(Keys.H, false), "Held accepted press repeats normally");
                blocker.TempDisable = true; blocker.AllowKeyUp(Keys.H); blocker.TempDisable = false;
                now += 10; Check(blocker.AllowKeyDown(Keys.H, false), "Release while paused clears prior timing and held state");
                blocker.AllowKeyUp(Keys.H); now += 10;
                Check(!blocker.AllowKeyDown(Keys.H, false), "Resumed filtering blocks a subsequent rapid duplicate");
                blocker.ResetInputState(); now += 1000;
                Check(blocker.AllowKeyDown(Keys.H, false), "Reset clears old timing and block state");
                blocker.AllowKeyUp(Keys.H); blocker.KeysToChatterTime[Keys.H] = 0;
                now++; Check(blocker.AllowKeyDown(Keys.H, false), "Per-key zero override bypasses global threshold");
                blocker.ResetInputState(); blocker.MeasureMode = KeyBlocker.MeasureFrom.Release; blocker.KeysToChatterTime[Keys.H] = 100;
                now += 1000; blocker.AllowKeyDown(Keys.H, false); now += 500; blocker.AllowKeyUp(Keys.H); now += 50;
                Check(!blocker.AllowKeyDown(Keys.H, false), "Release measurement blocks after a long hold");
                var map = new AcceleratedKeyMap<int>(); map[(Keys)(-1)] = 42;
                Check(map[(Keys)(-1)] == 42, "Negative key values cannot index acceleration array");
                Keys parsed;
                Check(!KeysHelper.TryGetKey("-1", out parsed) && !KeysHelper.TryGetKey("65536", out parsed), "Invalid numeric config keys rejected");

                using (var interceptor = new KeyboardInterceptor(blocker, false))
                {
                    int observed = 0;
                    interceptor.InputCapture = (key, isDown, injected) => { observed++; return key == Keys.H && !injected; };
                    IntPtr data = Marshal.AllocHGlobal(32);
                    try
                    {
                        for (int i = 0; i < 32; i++) Marshal.WriteByte(data, i, 0);
                        Marshal.WriteInt32(data, (int)Keys.H);
                        Check(interceptor.KeyboardHookCallback(0, (IntPtr)KeyboardInterceptor.WM_KEYDOWN, data) == (IntPtr)1 && observed == 1, "Calibration sees physical press before blocker");
                        Check(interceptor.KeyboardHookCallback(0, (IntPtr)KeyboardInterceptor.WM_KEYUP, data) == (IntPtr)1 && observed == 2, "Calibration captures release before blocker");
                        int before = observed;
                        interceptor.MouseHookCallback(-1, (IntPtr)KeyboardInterceptor.WM_MOUSEWHEEL, IntPtr.Zero);
                        Check(observed == before, "Negative hook code passes through without reading pointer");
                        interceptor.KeyboardHookCallback(-1, (IntPtr)KeyboardInterceptor.WM_KEYDOWN, IntPtr.Zero);
                        Check(observed == before, "Negative keyboard hook code also avoids dereferencing input data");
                        Keys mouseKey = Keys.None;
                        bool mouseDown = false;
                        interceptor.InputCapture = (key, down, injected) => { mouseKey = key; mouseDown = down; return true; };
                        Marshal.WriteInt32(data, 8, 0x20000);
                        Check(interceptor.MouseHookCallback(0, (IntPtr)KeyboardInterceptor.WM_XBUTTONDOWN, data) == (IntPtr)1
                            && mouseKey == KeysHelper.KEY_MOUSE_FORWARD && mouseDown, "Unified mouse dispatch preserves forward-button press identity");
                        Check(interceptor.MouseHookCallback(0, (IntPtr)KeyboardInterceptor.WM_XBUTTONUP, data) == (IntPtr)1
                            && mouseKey == KeysHelper.KEY_MOUSE_FORWARD && !mouseDown, "Unified mouse dispatch preserves button release identity");
                        interceptor.MouseHookCallback(0, (IntPtr)0x0200, IntPtr.Zero);
                    }
                    finally { Marshal.FreeHGlobal(data); }
                }

                Program.BackgroundMode = BackgroundMode.Silent;
                Check(HotKeys.Parse("control + alt + f12", out HotKeys.KeyModifiers modifiers) == Keys.F12
                    && modifiers == (HotKeys.KeyModifiers.Control | HotKeys.KeyModifiers.Alt), "Hotkey parsing keeps modifiers separate from its main key");
                bool modifierOnlyRejected = false;
                try { HotKeys.Parse("control + shift", out modifiers); } catch (FormatException) { modifierOnlyRejected = true; }
                Check(modifierOnlyRejected, "Modifier-only hotkeys are rejected before native registration");
                var config = blocker.GetConfigurationString();
                Check(config.Contains("background_mode: Silent") && config.Contains("key.H: 100"), "Background mode and key override serialized");
                var roundtrip = new KeyBlocker(false);
                foreach (string line in config.Split('\n')) roundtrip.ApplyConfigSetting(line);
                Check(Program.BackgroundMode == BackgroundMode.Silent && Program.DisableTrayIcon && roundtrip.KeysToChatterTime[Keys.H] == 100, "Configuration round trip preserves silent mode");
                Program.BackgroundMode = BackgroundMode.Tray;
                Check(!Program.DisableTrayIcon, "Tray visibility is derived from mode rather than stale duplicate state");

                var fresh = new KeyBlocker(false) { IsEnabled = true, TimeProvider = () => 1, GlobalChatterTimeLimit = uint.MaxValue };
                Check(fresh.AllowKeyDown(Keys.A, false), "First press passes even with very large threshold");
                fresh.GlobalChatterTimeLimit = 0; fresh.BlockAllInputsKeySet = new[] { Keys.Pause }; fresh.ResetInputState();
                Check(!fresh.AllowKeyDown(Keys.Pause, false) && !fresh.AllowKeyDown(Keys.Pause, false), "Temporary full block works with global window zero and held repeats");
                fresh.AllowKeyUp(Keys.Pause);
                Check(fresh.AllowKeyDown(Keys.A, false), "Temporary full block releases normally");

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Program.BackgroundMode = BackgroundMode.Tray;
                Program.Interceptor = null;
                string output = Path.GetDirectoryName(Application.ExecutablePath);
                using (var form = new MainBlockerForm(true))
                {
                    Program.Blocker.KeysToChatterTime[Keys.H] = 144;
                    Program.Blocker.KeysToChatterTime[Keys.Space] = 60;
                    form.PushKeysToGrid();
                    var button=Descendants(form).OfType<RetroButton>().First(b=>b.Text=="Clear all");
                    using(var image=new Bitmap(button.Width,button.Height)) {
                        button.DrawToBitmap(image,button.ClientRectangle);
                        Check(button.FlatAppearance.BorderSize==0 && image.GetPixel(image.Width-1,0).ToArgb()==button.Parent.BackColor.ToArgb(),"Rounded buttons leave no native square border at the corners");
                        button.Enabled=false;button.DrawToBitmap(image,button.ClientRectangle);
                        Check(image.GetPixel(image.Width-1,image.Height-1).ToArgb()==button.Parent.BackColor.ToArgb(),"Disabled rounded button corners blend with their parent");button.Enabled=true;
                    }
                    var tabs = Descendants(form).OfType<TabControl>().Single();
                    foreach (TabPage tab in tabs.TabPages)
                    {
                        tabs.SelectedTab = tab;
                        Render(form, Path.Combine(output, "preview-" + tab.Text.Replace(" ", "-") + ".png"));
                    }
                    var cat=Descendants(form).OfType<SleepingCat>().Single();
                    var sprites=(List<Bitmap>)typeof(SleepingCat).GetProperty("frames",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(cat);
                    Check(sprites.Count==8 && sprites.All(b=>b.Width<=80 && b.Height<=44),"Original cat animation retains all eight small frames");
                    bool blue=false, transparent=false, opaque=false, differs=false;
                    foreach(var sprite in sprites)for(int y=0;y<sprite.Height;y++)for(int x=0;x<sprite.Width;x++) {
                        var pixel=sprite.GetPixel(x,y);transparent|=pixel.A==0;opaque|=pixel.A>0;
                        blue|=pixel.A>0 && pixel.B>50 && pixel.B>pixel.R*1.5 && pixel.B>pixel.G*1.5;
                        differs|=pixel!=sprites[0].GetPixel(x,y);
                    }
                    Check(!blue && transparent && opaque,"Cat rendering removes blue while keeping transparent space and opaque artwork");
                    Check(differs,"Breathing frames retain their motion");
                    Check(cat.Bottom<=cat.Parent.ClientSize.Height,"Small cat stays fully inside the header");
                    sprites[0].Save(Path.Combine(output,"preview-cat.png"));
                    form.Loading=false;form.SetEnabled(true);
                    Check(cat.IsActive,"Block Chatter toggle selects the fly-swatting animation immediately");
                    var activeSprites=(List<Bitmap>)typeof(SleepingCat).GetProperty("frames",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(cat);
                    Check(activeSprites.Count==32 && activeSprites.All(b=>b.Width<=80 && b.Height<=44),"Active cat preserves all 32 small animation frames");
                    bool activeBlue=false;
                    foreach(var sprite in activeSprites)for(int y=0;y<sprite.Height;y++)for(int x=0;x<sprite.Width;x++) {
                        var pixel=sprite.GetPixel(x,y);
                        activeBlue|=pixel.A>0 && pixel.B>50 && pixel.B>pixel.R*1.5 && pixel.B>pixel.G*1.5;
                    }
                    Check(!activeBlue,"Fly-swatting animation also removes the blue background");
                    tabs.SelectedTab=tabs.TabPages[0];Render(form,Path.Combine(output,"preview-Keys-active.png"));
                    form.SetEnabled(false);form.Loading=true;
                    Check(!cat.IsActive,"Turning Block Chatter off restores the sleeping animation");
                    var about=Descendants(form).OfType<TextBox>().Single(t=>t.AccessibleName=="About Chatter Block and license");
                    string originalLicense;
                    using(var reader=new StreamReader(typeof(MainBlockerForm).Assembly.GetManifestResourceStream("ChatterBlock.License")))originalLicense=reader.ReadToEnd();
                    Check(about.Text.Replace("\r\n","\n").Contains(originalLicense.Replace("\r\n","\n")),"About preserves the complete original license verbatim");
                    Check(about.ReadOnly && about.Text.Contains("adamslab.ca") && about.Text.Contains("https://github.com/FreneticLLC/KeyboardChatterBlocker") && about.Text.Contains("Copyright (c) 2019-2024 Alex"),"About contains source attribution and the complete original MIT license");
                    Check(tabs.TabPages.Count == 5 && !tabs.TabPages.Cast<TabPage>().Any(p => p.Text == "Activity" || p.Text == "Stats"),
                        "Configuration and About pages are available; tracking page stays hidden by default");
                    Check(form.FormBorderStyle == FormBorderStyle.None && form.Region != null
                        && !form.Region.IsVisible(0, 0) && form.Region.IsVisible(form.Width / 2, form.Height / 2),
                        "Main window uses custom chrome and rounded corners");
                    Check(HasContinuousWindowBorder(form), "Black border stays continuous around all four rounded corners");
                    var frame = form.Controls.OfType<WindowFrame>().Single();
                    Check(form.Controls.GetChildIndex(frame) == 0 && !frame.TabStop
                        && !frame.Region.IsVisible(form.Width / 2, form.Height / 2),
                        "Frame sits above content without covering controls or taking keyboard focus");
                    Size normalSize = form.Size;
                    form.Size = new Size(normalSize.Width + 180, normalSize.Height + 120);
                    form.PerformLayout();
                    Check(HasContinuousWindowBorder(form), "Rounded border stays continuous after resizing");
                    form.Size = normalSize;
                    form.PerformLayout();
                    Check(HasContinuousWindowBorder(form), "Rounded border stays continuous after restoring its size");
                    Check(Descendants(form).OfType<Button>().Count(b => b.AccessibleName == "Minimize window"
                        || b.AccessibleName == "Close window") == 2, "Integrated title bar has accessible minimize and close controls");
                    form.ShowInTaskbar = true;
                    IntPtr originalHandle = form.Handle;
                    Program.BackgroundMode = BackgroundMode.Silent;
                    form.HideForm();
                    Check(!form.Visible && form.Handle == originalHandle, "Silent hide preserves the window handle used by recovery hotkeys");
                    Program.BackgroundMode = BackgroundMode.Tray;
                    using (var interceptor = new KeyboardInterceptor(Program.Blocker, false))
                    {
                        Program.Interceptor=interceptor;Program.Blocker.IsEnabled=true;
                        Program.Blocker.KeysToChatterTime[Keys.H]=200;
                        Program.Blocker.KeysToChatterTime[Keys.A]=75;
                        Program.Blocker.KeysToChatterTime[Keys.J]=null;
                        double elapsed=100;form.CalibrationClock=()=>elapsed;
                        form.CalibrationHasFocus=()=>true;form.Loading=false;
                        form.Show();Application.DoEvents();
                        var calibrationTab=tabs.TabPages.Cast<TabPage>().Single(t=>t.Text=="Calibration");
                        tabs.SelectedTab=calibrationTab;
                        Check(interceptor.InputCapture!=null,"Selecting Calibration starts capture without pressing Calibrate");
                        form.CaptureCalibration(Keys.B,true,false);elapsed+=10;form.CaptureCalibration(Keys.B,false,false);
                        Invoke(form,"BeginCalibration");
                        var liveSession=(CalibrationSession)typeof(MainBlockerForm).GetField("calibrationSession",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(form);
                        Check(liveSession.Inputs[Keys.B].Samples.Count==1,"Calibrate shortcut does not reset an already-listening tab");
                        tabs.SelectedTab=tabs.TabPages[0];
                        Check(interceptor.InputCapture==null && liveSession.Inputs.Count==0,"Leaving Calibration clears samples and releases capture");
                        tabs.SelectedTab=calibrationTab;
                        Check(interceptor.InputCapture!=null,"Returning to Calibration automatically listens again");
                        form.CalibrationHasFocus=()=>false;Invoke(form,"OnDeactivate",EventArgs.Empty);
                        Check(interceptor.InputCapture==null && !form.CaptureCalibration(Keys.A,true,false),"Background window never records calibration input");
                        form.CalibrationHasFocus=()=>true;Invoke(form,"OnActivated",EventArgs.Empty);
                        Check(interceptor.InputCapture!=null,"Returning focus to Calibration re-arms capture without a button");
                        for(int i=0;i<7;i++) {
                            elapsed=100+i*650;Check(form.CaptureCalibration(Keys.H,true,false),"Calibration accepts any key immediately");
                            elapsed+=20;form.CaptureCalibration(Keys.H,false,false);
                            elapsed+=20;form.CaptureCalibration(Keys.H,true,false);
                            elapsed+=2;form.CaptureCalibration(Keys.H,false,false);
                            elapsed=250+i*650;form.CaptureCalibration(Keys.A,true,false);elapsed+=20;form.CaptureCalibration(Keys.A,false,false);
                            elapsed=350+i*650;form.CaptureCalibration(Keys.J,true,false);elapsed+=10;form.CaptureCalibration(Keys.J,false,false);
                            elapsed+=10;form.CaptureCalibration(Keys.J,true,false);elapsed+=2;form.CaptureCalibration(Keys.J,false,false);
                            form.CalibrationTick();
                        }
                        Check(Program.Blocker.KeysToChatterTime[Keys.H]==50 && Program.Blocker.KeysToChatterTime[Keys.J]==30,"Interleaved keys receive independent filters without waiting for a pause");
                        Check(Program.Blocker.KeysToChatterTime[Keys.A]==75,"Clean taps never replace an existing filter with zero");
                        Check(interceptor.InputCapture!=null,"Automatic assignment keeps calibration listening to all keys");
                        elapsed+=300000;form.CalibrationTick();
                        Check(interceptor.InputCapture!=null,"Long idle gaps do not end a calibration session");
                        Render(form,Path.Combine(output,"preview-calibration-live.png"));
                        form.FinishCalibration();
                        Check(interceptor.InputCapture==null,"Done releases calibration capture");
                        form.UndoKeys();Check(Program.Blocker.KeysToChatterTime[Keys.H]==200 && !Program.Blocker.KeysToChatterTime[Keys.J].HasValue,"One Undo restores a batch of automatically assigned filters");
                        Check(tabs.SelectedTab.Text=="Keys","Done returns to Keys instead of leaving a dead calibration tab");
                        form.Show();Application.DoEvents();
                        tabs.SelectedTab=calibrationTab;
                        Check(interceptor.InputCapture!=null,"Calibration remains reusable after Done");
                        form.CaptureCalibration(Keys.A,true,false);form.HideForm();
                        Check(interceptor.InputCapture==null,"Hiding window stops and clears calibration");
                        Program.Interceptor=null;
                    }
                    int beforeClear=Program.Blocker.KeysToChatterTime.MainDictionary.Count;
                    form.ConfirmClear=()=>false;Invoke(form,"ClearKeys",null,EventArgs.Empty);
                    Check(Program.Blocker.KeysToChatterTime.MainDictionary.Count==beforeClear,"Clear all preserves entries when confirmation is declined");
                    form.ConfirmClear=()=>true;Invoke(form,"ClearKeys",null,EventArgs.Empty);
                    Check(!Program.Blocker.KeysToChatterTime.MainDictionary.Any(p=>p.Value.HasValue),"Confirmed clear removes all key overrides");
                    form.UndoKeys();Check(Program.Blocker.KeysToChatterTime.MainDictionary.Count==beforeClear,"Undo restores a cleared key list");
                    var tracking=Descendants(form).OfType<CheckBox>().Single(c=>c.Text=="Track chatter statistics");
                    form.ConfirmTracking=()=>false;tracking.Checked=true;
                    Check(!Program.Blocker.Metrics.Enabled && !tracking.Checked,"Tracking refuses activation when consent is declined");
                    form.ConfirmTracking=()=>true;tracking.Checked=true;
                    Program.Blocker.Metrics.Record(Keys.A,20);Program.Blocker.Metrics.Record(Keys.A,35);Program.Blocker.Metrics.Record(Keys.H,81);Invoke(form,"UpdateMetrics");
                    Render(form,Path.Combine(output,"preview-Chatter.png"));
                    Check(Program.Blocker.Metrics.Enabled && tabs.TabPages.Cast<TabPage>().Any(t=>t.Text=="Chatter"),"Consent enables integrated graph page");
                    var perKeyGrid=Descendants(form).OfType<DataGridView>().Single(g=>g.AccessibleName=="Per-key chatter summaries");
                    Check(perKeyGrid.Rows.Count==2 && Convert.ToString(perKeyGrid.Rows[0].Cells[0].Value)=="A","Statistics table separates each key in alphabetic rows");
                    perKeyGrid.CurrentCell=perKeyGrid.Rows[1].Cells[0];
                    var graph=Descendants(form).OfType<ChatterGraph>().Single();
                    Check(graph.Summary.Key==Keys.H && graph.Summary.Count==1,"Selecting a key switches its interactive histogram");
                    tracking.Checked=false;
                    Check(Program.Blocker.Metrics.KeyCount==0 && !tabs.TabPages.Cast<TabPage>().Any(t=>t.Text=="Chatter"),"Stopping tracking clears metrics and removes page");
                    using (var manual = new KeyConfigurationForm { Key = Keys.H }) Render(manual, Path.Combine(output, "preview-manual.png"));
                    using (var selectInterceptor = new KeyboardInterceptor(Program.Blocker, false))
                    using (var select = new KeySelectionForm(KeySelectionMode.Add))
                    {
                        Program.Interceptor = selectInterceptor;
                        Render(select, Path.Combine(output, "preview-select.png"));
                        Check(select.HandleInput(Keys.LControlKey, true, false), "Add-input capture recognizes the physical left modifier");
                        select.HandleInput(Keys.LControlKey, false, false);
                        Application.DoEvents();
                        Check(select.SelectedKey == Keys.LControlKey && !Program.Blocker.KeysToChatterTime[Keys.LControlKey].HasValue,
                            "Add-input selection returns the exact key without saving until accepted by the parent");
                        Program.Interceptor = null;
                    }
                    Program.Blocker.KeysToChatterTime[Keys.A] = null;
                    Program.Blocker.GlobalChatterTimeLimit = 135;
                    Program.Blocker.KeysToChatterTime[Keys.H] = 200;
                    Program.Blocker.KeysToChatterTime[Keys.Space] = 0;
                    form.AddAllKeysButton_Click(null, EventArgs.Empty);
                    Check(Program.Blocker.KeysToChatterTime[Keys.A] == 135 && Program.Blocker.KeysToChatterTime[Keys.F12] == 135
                        && Program.Blocker.KeysToChatterTime[Keys.LControlKey] == 135,
                        "Quick-add fills missing letter, function and modifier keys with current default");
                    Check(Program.Blocker.KeysToChatterTime[Keys.H] == 200 && Program.Blocker.KeysToChatterTime[Keys.Space] == 0,
                        "Quick-add preserves custom timing and zero overrides");
                    Check(!Program.Blocker.KeysToChatterTime[KeysHelper.KEY_MOUSE_LEFT].HasValue
                        && !Program.Blocker.KeysToChatterTime[KeysHelper.KEY_WHEEL_CHANGE].HasValue
                        && !Program.Blocker.KeysToChatterTime[Keys.Packet].HasValue,
                        "Quick-add excludes mouse, wheel and software packet inputs");
                    string bulkConfig = File.ReadAllText(KeyBlocker.CONFIG_FILE);
                    Check(bulkConfig.Contains("key.A: 135") && bulkConfig.Contains("key.Space: 0"), "Quick-add saves new defaults and existing overrides");
                    int keyCount = Program.Blocker.KeysToChatterTime.MainDictionary.Count;
                    form.AddAllKeysButton_Click(null, EventArgs.Empty);
                    Check(Program.Blocker.KeysToChatterTime.MainDictionary.Count == keyCount
                        && File.ReadAllText(KeyBlocker.CONFIG_FILE) == bulkConfig, "Repeated quick-add adds no duplicates or config writes");
                    Program.Blocker.KeysToChatterTime[Keys.B] = null;
                    Program.Blocker.GlobalChatterTimeLimit = 70;
                    form.AddAllKeysButton_Click(null, EventArgs.Empty);
                    Check(Program.Blocker.KeysToChatterTime[Keys.B] == 70 && Program.Blocker.KeysToChatterTime[Keys.A] == 135,
                        "Quick-add restores a removed key with the latest default without changing existing keys");
                    tabs.SelectedTab = tabs.TabPages[0];
                    Render(form, Path.Combine(output, "preview-Keys-All.png"));
                    string settingsBeforeSelection = File.ReadAllText(KeyBlocker.CONFIG_FILE);
                    using (var selectorInterceptor = new KeyboardInterceptor(Program.Blocker, false))
                    using (var selector = new KeySelectionForm(KeySelectionMode.Update))
                    {
                        Program.Interceptor = selectorInterceptor;
                        Render(selector, Path.Combine(output, "preview-update-key.png"));
                        Check(!selector.HandleInput(Keys.Z, true, true) && !selector.SelectedKey.HasValue,
                            "Update-key selection ignores software-injected input");
                        Check(selector.HandleInput(Keys.Z, true, false) && !selector.SelectedKey.HasValue,
                            "Update-key captures the requested key before filtering and waits for release");
                        Check(selector.HandleInput(Keys.Z, false, false), "Update-key consumes the selected release");
                        Application.DoEvents();
                        Check(selector.SelectedKey == Keys.Z && selectorInterceptor.InputCapture == null,
                            "Update-key selection closes and releases capture after one physical key");
                        Check(form.FocusKeyEntry(Keys.Z), "Update-key jumps to a configured key in a long list");
                        var grid = Descendants(form).OfType<DataGridView>().Single(g => g.Columns.Count == 3);
                        Check(grid.CurrentCell.ColumnIndex == 1 && Convert.ToString(grid.CurrentRow.Cells[0].Value) == Keys.Z.Stringify()
                            && grid.CurrentRow.Selected, "Selected key row and its timing cell are ready for adjustment");
                        Check(!form.FocusKeyEntry(Keys.Packet) && File.ReadAllText(KeyBlocker.CONFIG_FILE) == settingsBeforeSelection,
                            "Finding a key never adds entries or writes input selections to settings");
                        Program.Interceptor = null;
                    }

                    var legacySettings = new KeyBlocker(false);
                    legacySettings.ApplyConfigSetting("save_stats: true");
                    legacySettings.ApplyConfigSetting("save_chatter_log: true");
                    Check(!legacySettings.GetConfigurationString().Contains("save_stats") && !legacySettings.GetConfigurationString().Contains("save_chatter_log"),
                        "Legacy log settings cannot enable or persist activity recording");
                    string[] oldFiles = { "chatter_log.csv", "chatter_log.csv.tmp", "blocker_stats.csv" };
                    foreach (string name in oldFiles) File.WriteAllText(Path.Combine(KeyBlocker.ConfigFolder, name), "old activity");
                    string unrelated = Path.Combine(KeyBlocker.ConfigFolder, "keep-unrelated.txt");
                    File.WriteAllText(unrelated, "keep");
                    KeyBlocker.RemoveLegacyActivityFiles();
                    Check(oldFiles.All(name => !File.Exists(Path.Combine(KeyBlocker.ConfigFolder, name)))
                        && File.ReadAllText(unrelated) == "keep" && File.ReadAllText(KeyBlocker.CONFIG_FILE) == settingsBeforeSelection,
                        "Legacy cleanup deletes only former activity files, preserving settings and unrelated files");
                    File.Delete(unrelated);
                    string[] filesBeforeTyping = Directory.GetFiles(KeyBlocker.ConfigFolder).OrderBy(p => p).ToArray();
                    var privateBlocker = new KeyBlocker(false) { IsEnabled = true, TimeProvider = () => now };
                    for (int i = 0; i < 100; i++) { now += 30; privateBlocker.AllowKeyDown(Keys.A, false); privateBlocker.AllowKeyUp(Keys.A); }
                    Check(Directory.GetFiles(KeyBlocker.ConfigFolder).OrderBy(p => p).SequenceEqual(filesBeforeTyping)
                        && File.ReadAllText(KeyBlocker.CONFIG_FILE) == settingsBeforeSelection,
                        "Simulated typing creates no files and writes no keystrokes into settings");
                    Check(typeof(KeyBlocker).GetField("StatsKeyCount") == null && typeof(KeyBlocker).GetField("KeyBlockedEvent") == null,
                        "Filtering engine has no press counters or activity event stream");
                    now += 1000;
                    privateBlocker.ForgetExpiredInputs();
                    Check(privateBlocker.KeysToLastPressTime.MainDictionary.Count == 0
                        && privateBlocker.KeysToLastReleaseTime.MainDictionary.Count == 0
                        && privateBlocker.KeyIsDown.MainDictionary.Count == 0,
                        "Expired filtering state removes timestamps and input identities from memory maps");
                    privateBlocker.AllowKeyDown(Keys.A, false);
                    now += 1000; privateBlocker.ForgetExpiredInputs();
                    Check(privateBlocker.KeyIsDown[Keys.A], "Privacy expiration preserves the state needed for a held key");
                    privateBlocker.TempDisable = true; privateBlocker.ForgetExpiredInputs();
                    Check(privateBlocker.KeyIsDown.MainDictionary.Count == 0 && privateBlocker.KeysToLastPressTime[Keys.A] == 0,
                        "Paused filtering clears rolling state and acceleration arrays");
                    privateBlocker.AllowKeyDown(Keys.B, false); privateBlocker.AllowKeyUp(Keys.B);
                    Check(privateBlocker.KeyIsDown.MainDictionary.Count == 0 && privateBlocker.KeysToLastReleaseTime.MainDictionary.Count == 0,
                        "Typing while paused retains no key state or timing");
                    Check(!KeyBlocker.IsLocalStoragePath(@"\\server\share\config") && KeyBlocker.IsLocalStoragePath(KeyBlocker.ConfigFolder),
                        "Settings storage rejects network-share paths");
                    string binaryText = System.Text.Encoding.UTF8.GetString(File.ReadAllBytes(Application.ExecutablePath));
                    Check(binaryText.Contains("level=\"asInvoker\" uiAccess=\"false\""), "Built executable embeds a non-elevating application manifest");
                    Check(!typeof(Program).Assembly.GetReferencedAssemblies().Any(a => a.Name.StartsWith("System.Net", StringComparison.Ordinal)
                        || a.Name == "Microsoft.VisualBasic"), "Executable has no network-library or legacy CSV-parser dependency");
                }
                Console.WriteLine(count + " checks passed. UI previews saved beside the test executable.");
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        }

        private static IEnumerable<Control> Descendants(Control root)
        {
            foreach (Control child in root.Controls) { yield return child; foreach (var next in Descendants(child)) yield return next; }
        }
        private static void Invoke(object target, string method, params object[] args)
        {
            target.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(target, args);
        }
        private static bool HasContinuousWindowBorder(Form form)
        {
            using (var bitmap = RenderWindow(form))
            {
                double[,] corners = { { 22, 22, 22, 180 }, { form.ClientSize.Width - 22, 22, 22, 270 },
                    { form.ClientSize.Width - 48, form.ClientSize.Height - 48, 48, 0 }, { 22, form.ClientSize.Height - 22, 22, 90 } };
                for (int corner = 0; corner < 4; corner++)
                    for (int angle = 0; angle <= 90; angle += 3)
                    {
                        double radians = (corners[corner, 3] + angle) * Math.PI / 180;
                        int x = (int)Math.Round(corners[corner, 0] + (corners[corner, 2] - 1.5) * Math.Cos(radians));
                        int y = (int)Math.Round(corners[corner, 1] + (corners[corner, 2] - 1.5) * Math.Sin(radians));
                        if (bitmap.GetPixel(x, y).ToArgb() != Color.Black.ToArgb()) return false;
                    }
                return bitmap.GetPixel(form.Width / 2, 1).ToArgb() == Color.Black.ToArgb()
                    && bitmap.GetPixel(1, form.Height / 2).ToArgb() == Color.Black.ToArgb()
                    && bitmap.GetPixel(form.Width - 2, form.Height / 2).ToArgb() == Color.Black.ToArgb()
                    && bitmap.GetPixel(form.Width / 2, form.Height - 2).ToArgb() == Color.Black.ToArgb();
            }
        }

        private static Bitmap RenderWindow(Form form)
        {
            var bitmap = new Bitmap(form.Width, form.Height);
            form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
            // DrawToBitmap reverses sibling order; restore the frame's native topmost position.
            foreach (WindowFrame frame in form.Controls.OfType<WindowFrame>())
                frame.DrawToBitmap(bitmap, frame.Bounds);
            return bitmap;
        }

        private static void Render(Form form, string path)
        {
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-32000, -32000);
            form.ShowInTaskbar = false;
            form.Show();
            Application.DoEvents();
            form.PerformLayout();
            using (var bitmap = RenderWindow(form))
            using (var rounded = new Bitmap(form.Width, form.Height))
            using (var graphics = Graphics.FromImage(rounded))
            {
                if (form.Region != null) graphics.SetClip(form.Region, System.Drawing.Drawing2D.CombineMode.Replace);
                graphics.DrawImageUnscaled(bitmap, 0, 0);
                rounded.Save(path);
            }
            form.Hide();
        }
    }
}
