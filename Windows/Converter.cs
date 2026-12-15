using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using System.Text;
class Converter : Form {
 TextBox src=new TextBox(), dst=new TextBox();
 CheckBox compat=new CheckBox();
 Button start=new Button(), pick=new Button(), save=new Button(), folder=new Button();
 ProgressBar bar=new ProgressBar();
 Label status=new Label();
 volatile bool cancel;
 bool busy;
 string last;
 static string engine=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"tools","ffmpeg.exe");
 static void Setup(Func<bool> stopped){
  const string expected="8883A3DFFBD0A16CF4EF95206EA05283F78908DBFB118F73C83F4951DCC06D77";
  if(File.Exists(engine))return;
  Directory.CreateDirectory(Path.GetDirectoryName(engine));
  string temp=engine+"."+Guid.NewGuid().ToString("N");
  try{
   System.Net.ServicePointManager.SecurityProtocol=(System.Net.SecurityProtocolType)3072;
   var request=System.Net.WebRequest.Create("https://github.com/eugeneware/ffmpeg-static/releases/download/b6.1.1/ffmpeg-win32-x64.gz");
   ((System.Net.HttpWebRequest)request).UserAgent="M3U8-Converter/1.0"; request.Timeout=45000;
   using(var response=request.GetResponse())
   using(var stream=response.GetResponseStream())
   using(var file=File.Create(temp+".gz")){
    byte[] buf=new byte[65536];int n;
    while((n=stream.Read(buf,0,buf.Length))>0){
     if(stopped())throw new OperationCanceledException();
     file.Write(buf,0,n);
    }
   }
   using(var sha=System.Security.Cryptography.SHA256.Create())
   using(var file=File.OpenRead(temp+".gz")){
    if(BitConverter.ToString(sha.ComputeHash(file)).Replace("-","")!=expected)throw new Exception("下載檔案驗證失敗。");
    file.Position=0;
    using(var gz=new System.IO.Compression.GZipStream(file,System.IO.Compression.CompressionMode.Decompress))
    using(var dest=File.Create(temp))gz.CopyTo(dest);
   }
   if(stopped())throw new OperationCanceledException();
   File.Move(temp,engine);
  }finally{File.Delete(temp+".gz");File.Delete(temp);}
 }
 static string Q(string s){return "\""+s+"\"";}
 static string ConvertFile(string input,string output,bool encode,Func<bool> stopped,Action<double,double,string> report){
  input=input.Trim().Trim('"');
  Uri uri;
  bool web=Uri.TryCreate(input,UriKind.Absolute,out uri)&&(uri.Scheme=="https"||uri.Scheme=="http");
  if(input.IndexOfAny(new char[]{'"','\r','\n','\0'})>=0)throw new Exception("來源含有無效字元。");
  if(!web){
   if(!File.Exists(input)||!input.EndsWith(".m3u8",StringComparison.OrdinalIgnoreCase))throw new Exception("請選擇本機 .m3u8 或輸入 HTTP(S) 播放清單網址。");
   input=Path.GetFullPath(input);
  }
  Setup(stopped);
  output=Path.GetFullPath(output);
  if(!output.EndsWith(".mp4",StringComparison.OrdinalIgnoreCase)||!Directory.Exists(Path.GetDirectoryName(output)))throw new Exception("請選擇有效的 MP4 儲存位置。");
  if(File.Exists(output))throw new Exception("同名檔案已存在，請更換檔名。");
  string tmp=Path.Combine(Path.GetDirectoryName(output),Guid.NewGuid().ToString("N")+".part.mp4");
  string args="-hide_banner -nostdin -n -xerror -nostats -progress pipe:1 -protocol_whitelist "+(web?"http,https,tcp,tls,crypto":"file,http,https,tcp,tls,crypto")+" -rw_timeout 20000000 -f hls -i "+Q(input)+" -map 0:v:0? -map 0:a:0? -map_metadata -1 "+(encode?"-c:v libx264 -vf scale=ceil(iw/2)*2:ceil(ih/2)*2 -pix_fmt yuv420p -preset veryfast -crf 20 -c:a aac -b:a 160k":"-c copy")+" -movflags +faststart "+Q(tmp);
  try{
   using(var p=new Process()){
    p.StartInfo=new ProcessStartInfo(engine,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true};
    double duration=0,time=0; string why=null;
    p.ErrorDataReceived+=(s,e)=>{
     string line=e.Data??"";
     var m=Regex.Match(line,@"Duration: (\d+):(\d+):(\d+)");
     if(m.Success)duration=int.Parse(m.Groups[1].Value)*3600+int.Parse(m.Groups[2].Value)*60+int.Parse(m.Groups[3].Value);
     if(Regex.IsMatch(line,@"Failed to open segment|failed to reload playlist|skipping .*segment|Error when loading first segment",RegexOptions.IgnoreCase))why="部分影片分段讀取失敗，請確認分段齊全、連結仍有效。";
     if(line.Contains("401")&&line.Contains("HTTP")||line.Contains("403 Forbidden"))why="伺服器拒絕存取，請確認權限或更新網址。";
     if(line.Contains("No space left"))why="磁碟空間不足。";
    };
    p.OutputDataReceived+=(s,e)=>{
     string line=e.Data??""; long us;
     if(line.StartsWith("out_time_us=")&&long.TryParse(line.Substring(12),out us))time=Math.Max(0,us/1000000.0);
     if(line.StartsWith("speed="))report(time,duration,line.Substring(6).Trim());
    };
    p.Start();p.BeginErrorReadLine();p.BeginOutputReadLine();
    while(!p.WaitForExit(150))if(stopped()){try{p.Kill();}catch(InvalidOperationException){}break;}
    p.WaitForExit();
    if(stopped())throw new OperationCanceledException();
    if(why!=null)throw new Exception(why);
    if(p.ExitCode!=0||!File.Exists(tmp)||new FileInfo(tmp).Length<256)throw new Exception("轉換失敗，請檢查來源、分段與儲存權限。"+(encode?"":"也可勾選相容模式再試。"));
    File.Move(tmp,output);return output;
   }
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 void Add(Control c,string t,int x,int y,int w,int h){
  c.Text=t;c.SetBounds(x,y,w,h);Controls.Add(c);
  var b=c as Button;if(b!=null){b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.BackColor=Color.FromArgb(222,234,242);b.Cursor=Cursors.Hand;}
 }
 Converter(){
  Text="M3U8 Converter 1.0.0";Font=new Font("Microsoft JhengHei UI",11);ForeColor=Color.FromArgb(24,47,70);
  BackColor=Color.FromArgb(246,249,252);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
  ClientSize=new Size(660,450);
  Add(new Label{Font=new Font("Segoe UI",21,FontStyle.Bold)},"M3U8   →   MP4",26,17,360,45);
  Add(new Label(),"影片來源　貼上播放清單網址，或拖入 .m3u8 檔案",30,82,596,25);
  Add(src,"",32,110,480,32);Add(pick,"選擇檔案",522,106,106,35);
  Add(new Label(),"儲存位置",30,158,580,24);
  string dir=Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
  if(!Directory.Exists(dir))dir=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
  Add(dst,Path.Combine(dir,"影片_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".mp4"),32,186,480,32);
  Add(save,"另存為…",522,182,106,35);
  Add(compat,"相容模式　重新編碼為 H.264 / AAC，耗時較長",32,230,590,32);
  Add(bar,"",32,282,596,10);Add(status,"預設直接封裝，保留原始畫質。",30,305,598,55);
  Add(folder,"開啟資料夾",32,375,145,46);folder.Enabled=false;
  Add(start,"開始轉換",448,375,180,46);start.BackColor=Color.Teal;start.ForeColor=Color.White;
  AllowDrop=true;DragEnter+=(s,e)=>{if(!busy&&e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;};
  DragDrop+=(s,e)=>{if(!busy)LoadFile(((string[])e.Data.GetData(DataFormats.FileDrop))[0]);};
  pick.Click+=delegate{using(var d=new OpenFileDialog{Filter="播放清單|*.m3u8"})if(d.ShowDialog()==DialogResult.OK)LoadFile(d.FileName);};
  save.Click+=delegate{using(var d=new SaveFileDialog{Filter="MP4 影片|*.mp4",FileName="影片.mp4",OverwritePrompt=false})if(d.ShowDialog()==DialogResult.OK)dst.Text=d.FileName;};
  folder.Click+=delegate{Process.Start("explorer.exe","/select,"+Q(last));};
  start.Click+=Run;
  FormClosing+=(s,e)=>{if(busy){e.Cancel=true;cancel=true;status.Text="正在取消，請稍後再關閉。";}};
  AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
 }
 void LoadFile(string f){src.Text=f;dst.Text=Path.ChangeExtension(f,".mp4");}
 async void Run(object sender,EventArgs e){
  if(busy){cancel=true;start.Enabled=false;status.Text="正在取消…";return;}
  busy=true;cancel=false;
  src.Enabled=dst.Enabled=compat.Enabled=pick.Enabled=save.Enabled=folder.Enabled=false;
  start.Text="取消轉換";status.Text=File.Exists(engine)?"正在讀取播放清單…":"首次使用，正在下載並驗證 FFmpeg…";bar.Value=0;bar.Style=ProgressBarStyle.Marquee;
  string a=src.Text,b=dst.Text.Trim();bool mode=compat.Checked;
  try{
   last=await Task.Run(()=>ConvertFile(a,b,mode,()=>cancel,(t,d,v)=>BeginInvoke(new Action(()=>{
    if(cancel||!busy)return;
    if(d>0){bar.Style=ProgressBarStyle.Continuous;bar.Value=(int)Math.Min(99,100*t/d);}
    status.Text=string.Format("已處理 {0}　速度 {1}　{2}",TimeSpan.FromSeconds((int)t),v,d>0?bar.Value+"%":"");
   }))));
   bar.Value=100;folder.Enabled=true;status.Text="轉換完成　"+Path.GetFileName(last);
   dst.Text=Path.Combine(Path.GetDirectoryName(last),"影片_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+".mp4");
  }catch(OperationCanceledException){status.Text="已取消轉換。";bar.Value=0;}
  catch(Exception ex){status.Text=ex.Message;bar.Value=0;}
  finally{bar.Style=ProgressBarStyle.Continuous;busy=false;start.Text="開始轉換";start.Enabled=src.Enabled=dst.Enabled=compat.Enabled=pick.Enabled=save.Enabled=true;}
 }
 [STAThread]static int Main(string[] args){
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  if(args.Length>=2){try{ConvertFile(args[0],args[1],args.Length>2,()=>false,(a,b,c)=>{});return 0;}catch(Exception ex){Console.Error.WriteLine(ex.Message);return 1;}}
  using(var f=new Converter()){if(args.Length==1)f.LoadFile(args[0]);Application.Run(f);}return 0;
 }
}

