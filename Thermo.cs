using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using LibreHardwareMonitor.Hardware;

[assembly: System.Reflection.AssemblyVersion("1.2.0.0")]
class Thermo:Form {
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 [STAThread] static void Main(){
  SetProcessDPIAware();
  Application.EnableVisualStyles();
  try { Application.Run(new Thermo()); }
  catch(Exception e){MessageBox.Show(e.Message,"Thermo");}
 }
 readonly Computer pc=new Computer{IsCpuEnabled=true,IsGpuEnabled=true,IsStorageEnabled=true};
 readonly string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Thermo-position.txt");
 readonly Timer timer=new Timer{Interval=2000};
 readonly ToolTip tip=new ToolTip();
 class Row {public string label,name; public float? temp,load; public string id; public Trace trace;}
 static readonly int[] cpuStops={40,60,75,85}, gpuStops={40,60,73,80}, diskStops={35,50,65,75};
 static readonly Color[] palette={Color.FromArgb(86,174,255),Color.FromArgb(89,225,171),Color.FromArgb(255,182,72),Color.FromArgb(255,88,92)};
 static int[] Stops(string label){
  return label=="Processeur"?cpuStops:label=="Carte graphique"?gpuStops:diskStops;
 }
 static string Legend(string label){
  int[] a=Stops(label);
  return string.Format("Bleu ≤ {0} °C · Vert {1} °C · Orange {2} °C · Rouge ≥ {3} °C",a[0],a[1],a[2],a[3]);
 }
 public static Color Heat(string label,float value){
  var a=Stops(label);
  double t=Math.Round(value,MidpointRounding.AwayFromZero);
  if(t<=a[0])return palette[0];
  for(int i=1;i<a.Length;i++){
   if(t>a[i])continue;
   double f=(t-a[i-1])/(a[i]-a[i-1]);
   Color x=palette[i-1],y=palette[i];
   return Color.FromArgb((int)Math.Round(x.R+(y.R-x.R)*f),(int)Math.Round(x.G+(y.G-x.G)*f),(int)Math.Round(x.B+(y.B-x.B)*f));
  }
  return palette[3];
 }
 public class Trace {
  public List<PointF> points=new List<PointF>();
  public void Add(float time,float? value){
   points.RemoveAll(p=>p.X<time-60);
   points.Add(new PointF(time,value>=0 && value<=100?value.Value:float.NaN));
  }
 }
 readonly Dictionary<string,Trace> traces=new Dictionary<string,Trace>();
 readonly System.Diagnostics.Stopwatch clock=System.Diagnostics.Stopwatch.StartNew();
 void Record(){
  float now=(float)clock.Elapsed.TotalSeconds;
  foreach(var row in rows){
   string key=row.id??row.label;
   if(!traces.ContainsKey(key))traces[key]=new Trace();
   row.trace=traces[key];
   row.trace.Add(now,row.load);
  }
 }
 void Chart(Graphics g,Row row,int top){
  var points=row.trace.points;
  float now=points.Last().X;
  var state=g.Save();
  g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  using(var grid=new Pen(Color.FromArgb(43,56,72)))
  using(var line=new Pen(Color.FromArgb(119,193,255),1.6f*scale)){
   for(int i=0;i<3;i++)g.DrawLine(grid,S(246),top+S(12+i*12),S(322),top+S(12+i*12));
   PointF? prev=null;
   float last=0;
   foreach(var p in points){
    if(float.IsNaN(p.Y)){prev=null;continue;}
    var q=new PointF(S(322)-(now-p.X)*S(76)/60f,top+S(36)-p.Y*S(24)/100f);
    if(prev.HasValue&&p.X-last<5)g.DrawLine(line,prev.Value,q);
    prev=q; last=p.X;
   }
   if(prev.HasValue)g.FillEllipse(Brushes.LightSkyBlue,prev.Value.X-S(2),prev.Value.Y-S(2),S(4),S(4));
  }
  g.Restore(state);
 }
 List<Row> rows=new List<Row>();
 bool busy,closing,opened,disks=true;
 Point origin;
 float scale;
 int S(int x){return (int)Math.Round(x*scale);}
 void Corner(Screen s){
  var area=s.WorkingArea;
  Location=new Point(area.Right-Width-S(14),area.Top+S(14));
 }
 public static string ScreenName(string device){
  return device.Substring(device.LastIndexOf('\\')+1);
 }
 Button HeaderButton(string glyph,string title,int x, Color hover){
  var b=new Button{Text=glyph,AccessibleName=title,FlatStyle=FlatStyle.Flat,
   Bounds=new Rectangle(S(x),S(2),S(32),S(31)),Cursor=Cursors.Hand,
   Font=new Font("Segoe UI",12),ForeColor=Color.White,BackColor=BackColor};
  b.FlatAppearance.BorderSize=0;
  b.FlatAppearance.MouseOverBackColor=hover;
  tip.SetToolTip(b,title);
  Controls.Add(b);
  return b;
 }
 Thermo(){
  Text="Thermo"; FormBorderStyle=FormBorderStyle.None;
  StartPosition=FormStartPosition.Manual; TopMost=true; DoubleBuffered=true;
  BackColor=Color.FromArgb(19,24,33);
  using(var g=CreateGraphics()) scale=g.DpiX/96f;
  Size=new Size(S(388),S(118));
  Corner(Screen.AllScreens.FirstOrDefault(x=>!x.Primary)??Screen.PrimaryScreen);
  try{
   var a=File.ReadAllLines(path);
   var p=new Point(int.Parse(a[0]),int.Parse(a[1]));
   if(Screen.AllScreens.Any(x=>x.WorkingArea.Contains(new Rectangle(p,Size)))) Location=p;
   disks=bool.Parse(a[2]);
  }catch{}
  var menu=ContextMenuStrip=new ContextMenuStrip();
  foreach(var screen in Screen.AllScreens){
   var s=screen;
   menu.Items.Add("En haut à droite · "+ScreenName(s.DeviceName),null,(o,e)=>Corner(s));
  }
  var item=new ToolStripMenuItem("Afficher les disques"){Checked=disks,CheckOnClick=true};
  item.Click+=(o,e)=>{disks=item.Checked; RefreshData();};
  menu.Items.Add(item);
  menu.Items.Add("Diagnostic CPU",null,(o,e)=>{
   string pawn="inconnu";
   try{
    using(var key=Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\PawnIO"))
     pawn=key==null?"non détecté":"installation détectée";
   }catch{}
   var admin=new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent()).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
   MessageBox.Show(this,"PawnIO · "+pawn+"\nAdministrateur · "+(admin?"oui":"non")+"\n\n"+report,"Thermo 1.2.0 · Diagnostic CPU");
  });
  menu.Items.Add("Quitter",null,(o,e)=>Close());
  var options=HeaderButton("•••","Menu",317,Color.FromArgb(48,63,80));
  options.Click+=(o,e)=>menu.Show(options,new Point(options.Width,options.Height),ToolStripDropDownDirection.BelowLeft);
  HeaderButton("×","Fermer",351,Color.FromArgb(189,46,61)).Click+=(o,e)=>Close();
  MouseDown+=(o,e)=>{if(e.Button==MouseButtons.Left) origin=e.Location;};
  MouseMove+=(o,e)=>{
   if(e.Button==MouseButtons.Left){Left+=e.X-origin.X;Top+=e.Y-origin.Y;return;}
   int i=(e.Y-S(36))/S(49);
   string t=e.Y>=S(36)&&i<rows.Count? (e.X>=S(241)?(rows[i].load.HasValue?"Utilisation sur 60 s · 0 à 100 %":"Activité indisponible"):e.X>=S(155)?Legend(rows[i].label):rows[i].name):"Glisser pour déplacer";
   if(tip.GetToolTip(this)!=t)tip.SetToolTip(this,t);
  };
  timer.Tick+=(o,e)=>RefreshData();
  Shown+=(o,e)=>{RefreshData();timer.Start();};
  FormClosing+=(o,e)=>{
   timer.Stop();closing=true;
   if(busy){e.Cancel=true;return;}
   try{File.WriteAllLines(path,new[]{Left.ToString(),Top.ToString(),disks.ToString()});}catch{}
   try{pc.Close();}catch{}
  };
 }
 volatile string report="En attente de mesures";
 public static bool Valid(bool cpu,float? t){
  return t.HasValue && !float.IsNaN(t.Value) && !float.IsInfinity(t.Value) && (!cpu || (t.Value>=0.5f && t.Value<=125));
 }
 public static int Rank(string name){
  switch(name.ToLowerInvariant()){
   case "cpu package":case "gpu core":case "temperature":case "composite temperature":return 0;
   case "core (tctl/tdie)":case "cpu (tctl/tdie)":case "gpu temperature":return 1;
   case "core (tdie)":case "core max":return 2;
   case "core (tctl)":return 3;
   default:return name.EndsWith("(Tdie)",StringComparison.OrdinalIgnoreCase)?4:5;

  }
 }
 List<Row> Read(bool storage){
  if(!opened){pc.Open();opened=true;}
  var list=new List<Row>();
  foreach(var h in pc.Hardware){
   string kind=h.HardwareType.ToString();
   string label=kind=="Cpu"?"Processeur":kind.StartsWith("Gpu")?"Carte graphique":kind=="Storage"&&storage?"Disque":null;
   if(label==null)continue;
   var r=new Row{label=label,name=h.Name,id=h.Identifier.ToString()};
   try{
    h.Update();
    string target=kind=="Cpu"?"CPU Total":kind=="Storage"?"Total Activity":"GPU Core";
    var usage=h.Sensors.FirstOrDefault(x=>x.Name==target && (x.SensorType==SensorType.Load || kind=="Storage"));
    if(usage!=null && usage.Value>=0 && usage.Value<=100)r.load=usage.Value;
    var raw=h.Sensors.Where(s=>s.SensorType==SensorType.Temperature).ToArray();
    if(kind=="Cpu") report=h.Name+"\n"+(raw.Length==0?"Aucune sonde thermique":string.Join("\n",raw.Select(s=>s.Name+" · "+(s.Value.HasValue?s.Value+" °C":"indisponible"))));
    var sensor=raw.Where(s=>Valid(kind=="Cpu",s.Value))
     .OrderBy(s=>Rank(s.Name)).ThenByDescending(s=>s.Value).FirstOrDefault();
    if(sensor!=null){r.temp=sensor.Value;r.name+=" · "+sensor.Name;}
   }catch(Exception err){if(kind=="Cpu")report=err.Message;}
   if(kind=="Cpu"&&!r.temp.HasValue)r.name="Menu · Diagnostic CPU";
   if(label!="Disque"||r.temp.HasValue)list.Add(r);
  }
  foreach(string label in new[]{"Processeur","Carte graphique"})
   if(!list.Any(r=>r.label==label))list.Add(new Row{label=label,name="Capteur indisponible"});
  return list.OrderBy(r=>r.label=="Processeur"?0:r.label=="Disque"?2:1).ToList();
 }
 string status="Détection des capteurs…";
 async void RefreshData(){
  if(busy||closing)return;
  busy=true;
  bool d=disks;
  try{rows=await Task.Run(()=>Read(d));Record();}
  catch(Exception ex){rows.Clear();status="Erreur de lecture";tip.SetToolTip(this,ex.Message);}
  busy=false;
  if(closing){Close();return;}
  Height=S(36)+S(49)*Math.Max(1,rows.Count)+S(6);
  var area=Screen.FromControl(this).WorkingArea;
  if(Bottom>area.Bottom)Top=Math.Max(area.Top,area.Bottom-Height);
  Invalidate();
 }
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;
  Color mint=Color.FromArgb(91,229,193), muted=Color.FromArgb(158,174,197);
  using(var small=new Font("Segoe UI",8))
  using(var normal=new Font("Segoe UI",10,FontStyle.Bold))
  using(var number=new Font("Segoe UI",15,FontStyle.Bold)){
   Action<string,Font,Color,int,int,int,bool> draw=(str,f,c,x,y,w,right)=>
    TextRenderer.DrawText(g,str,f,new Rectangle(S(x),y,S(w),S(28)),c,
     TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|(right?TextFormatFlags.Right:TextFormatFlags.Left));
   draw("THERMO",normal,mint,12,S(3),110,false);
   draw("Utilisation · 60 s",small,muted,160,S(3),147,true);
   if(rows.Count==0)draw(status,normal,muted,12,S(40),220,false);
   int top=S(36);
   foreach(var r in rows){
    g.DrawLine(Pens.DarkSlateGray,S(14),top,S(374),top);
    draw(r.label,normal,Color.White,12,top+S(1),142,false);
    draw(r.name,small,muted,12,top+S(19),145,false);
    draw(r.temp.HasValue?r.temp.Value.ToString("0")+"°C":"—",number,r.temp.HasValue?Heat(r.label,r.temp.Value):muted,155,top+S(10),81,true);
    Chart(g,r,top);
    draw(r.load.HasValue?r.load.Value.ToString("0")+"%":"—",small,Color.LightSkyBlue,325,top+S(10),51,true);
    top+=S(49);
   }
  }
 }
}
