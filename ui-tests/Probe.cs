using System; using System.Diagnostics; using System.Reflection; using System.Threading; using System.Windows.Forms; using grapher;
static class P {
 const BindingFlags All = BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
 [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool QueryProcessCycleTime(IntPtr h, out ulong c);
 [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
 static ulong Cycles() { ulong c; QueryProcessCycleTime(GetCurrentProcess(), out c); return c; }
 static int paints;
 static RawAcceleration app; static AccelGUI gui; static int n;
 static PropertyInfo undrawn = typeof(grapher.Models.Mouse.MouseWatcher).GetProperty("Undrawn", All);
 static void Move() { n++; double x = 1+(n*7919%600)/10.0, ms = 1+(n%997)/9970.0;
  if (undrawn != null) undrawn.SetValue(gui.MouseWatcher, (ValueTuple<double,double,double>?)ValueTuple.Create(x,1.0,ms)); else gui.AccelCharts.MakeDots(x,1.0,ms); }
 static void Measure(string name, bool moving, int seconds) {
  Application.DoEvents(); long m0=GC.GetTotalMemory(true); int g0=GC.CollectionCount(0); var p=Process.GetCurrentProcess(); var c0=Cycles(); paints=0; var sw=Stopwatch.StartNew(); long sent=0;
  while (sw.ElapsedMilliseconds < seconds*1000) { if (moving) while (sent < sw.ElapsedMilliseconds) { Move(); sent++; } Application.DoEvents(); Thread.Sleep(5); }
  Console.WriteLine("{0,-18} Mcycles/s={1:0.0}  chart paints/s={2:0.0}  memory kept={3:0} KB  gc={4}", name, (Cycles()-c0)/1e3/sw.ElapsedMilliseconds, paints*1000.0/sw.ElapsedMilliseconds, (GC.GetTotalMemory(true)-m0)/1024.0, GC.CollectionCount(0)-g0); }
 [STAThread] static void Main() {
  for (int i=1;i<=8;i++) { var w=Stopwatch.StartNew(); var q=Process.Start(new ProcessStartInfo(typeof(RawAcceleration).Assembly.Location){WorkingDirectory=Environment.CurrentDirectory,UseShellExecute=false});
   q.WaitForInputIdle(); while (q.MainWindowHandle==IntPtr.Zero) { Thread.Sleep(5); q.Refresh(); } var ms=w.ElapsedMilliseconds; Thread.Sleep(2500); q.Refresh(); Console.WriteLine("launch "+i+": "+ms+" ms, private memory "+q.PrivateMemorySize64/1048576+" MB"); q.CloseMainWindow(); if(!q.WaitForExit(6000)) { q.Kill(); q.WaitForExit(); Console.WriteLine("killed"); } }
  Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
  for (int i=0;i<2;i++) { var sw=Stopwatch.StartNew(); app=new RawAcceleration(); app.Show(); Application.DoEvents(); Console.WriteLine("startup "+i+": "+sw.ElapsedMilliseconds+" ms"); if (i==0) { app.Close(); app.Dispose(); } }
  gui=(AccelGUI)typeof(RawAcceleration).GetProperty("AccelGUI",All).GetValue(app);
  foreach (var c in new[]{"AccelerationChart","VelocityChart","GainChart"}) ((Control)typeof(RawAcceleration).GetField(c,All).GetValue(app)).Paint+=(a,b)=>paints++;
  Measure("warmup",true,2);
  for (int r=1;r<=2;r++) { Measure("idle",false,6); Measure("moving 1000/s",true,6); app.WindowState=FormWindowState.Minimized; Measure("minimized idle",false,6); Measure("minimized moving",true,6); app.WindowState=FormWindowState.Normal; }
  var d=Stopwatch.StartNew(); for (int i=0;i<200;i++) { var x=gui.IsDirty; } Console.WriteLine("unapplied-changes check: "+d.Elapsed.TotalMilliseconds/200+" ms");
  d.Restart(); for (int i=0;i<20;i++) foreach (var q in Process.GetProcesses()) using(q) q.ProcessName.ToLower(); Console.WriteLine("process list: "+d.Elapsed.TotalMilliseconds/20+" ms");
  app.Close(); } }
