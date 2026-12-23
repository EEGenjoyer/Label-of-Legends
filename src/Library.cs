using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using System.Threading.Tasks;
static class Store {
 public static string Root=AppDomain.CurrentDomain.BaseDirectory;
 public static string Data=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LabelOfLegendsPublic");
 public static List<Sheet> Items=new List<Sheet>();
 public static List<string> Folders=new List<string>();
 public static JavaScriptSerializer Json=new JavaScriptSerializer{MaxJsonLength=int.MaxValue};
 public static string Parent(string path){int i=path.LastIndexOf('/');return i<0?"":path.Substring(0,i);}
 public static string Join(string a,string b){return a==""?b:a+"/"+b;}
 public class Library { public List<Sheet> Items;public List<string> Folders; }
 public static void Load(){
  Directory.CreateDirectory(Data);
  var file=Path.Combine(Data,"library.json");
  if(File.Exists(file)){var lib=Json.Deserialize<Library>(File.ReadAllText(file));Items=lib.Items;Folders=lib.Folders;}
 }
 public static void LoadSamples(){
  string original=Data;
  Data=Path.Combine(original,"SampleWorkspace");
  Load();
  if(File.Exists(Path.Combine(Data,"library.json")))return;
  foreach(string pref in new[]{"zoom.txt","language.txt"}){
   string source=Path.Combine(original,pref);
   if(File.Exists(source))File.Copy(source,Path.Combine(Data,pref),true);
  }
  string samples=Path.Combine(Root,"Samples");
  var files=new[]{"Animal_cell_en.png","Animal_cell_fr.png"}.Select(n=>Path.Combine(samples,n)).ToArray();
  if(!files.All(File.Exists))return;
  var pair=Task.Run(()=>files.Select(f=>Importer.Read(f,"Samples")).ToList()).GetAwaiter().GetResult();
  foreach(var item in pair)item.Marks.RemoveAll(m=>m.Text.Trim()=="9");
  Folders.Add("Samples");Items.AddRange(pair);Save();
 }
 public static void Save(){
  string path=Path.Combine(Data,"library.json");
  File.WriteAllText(path+".new",Json.Serialize(new Library{Items=Items,Folders=Folders}));
  if(File.Exists(path))File.Replace(path+".new",path,path+".bak");else File.Move(path+".new",path);
 }
 public static string Write(IEnumerable<Sheet> selected){
  var sheets=selected.SelectMany(x=>x.Pages()).ToArray();
  if(sheets.Length==0||sheets.Any(x=>x.Marks.Count==0))throw new Exception(Ui.T("Ajoutez des légendes dans Vérifier avant de lancer cet entraînement.","Add labels in Review before starting this exercise."));
  var slides=sheets.Select(s=>new {title=s.Caption??s.Title,credit=s.Credit,blanks=s.Blanks,groups=s.Groups,numeric=s.Marks.Select(m=>m.Numeric).ToArray(),extras=s.Marks.Select(m=>m.Extras).ToArray(),w=s.Width,h=s.Height,crop=s.Crop??new[]{0,0,s.Width,s.Height},masks=s.Marks.Select(m=>m.Box).ToArray(),answers=s.Marks.Select(m=>new[]{m.Text}.Concat(m.Aliases??new string[0]).ToArray()).ToArray(),image="data:image/png;base64,"+Convert.ToBase64String(File.ReadAllBytes(s.Path))}).ToArray();
  string html=Ui.Template(File.ReadAllText(Path.Combine(Root,"exercise.template")));
  // Keep the cursor notices with each self-contained HTML exercise.
  string notice=File.ReadAllText(Path.Combine(Root,"Licences","Lucide-LICENSE.txt"));
  html=html.Replace("</footer>","<details><summary>Lucide</summary><pre style='white-space:pre-wrap'>"+System.Net.WebUtility.HtmlEncode(notice)+"</pre></details></footer>");
  foreach(string name in new[]{"point","open","closed"})html=html.Replace("../_Training/assets/"+name+".cur","data:image/x-icon;base64,"+Convert.ToBase64String(File.ReadAllBytes(Path.Combine(Root,"_Training","assets",name+".cur"))));
  html=html.Replace("__TOTAL__",sheets.Sum(x=>x.Marks.Count).ToString()).Replace("__DATA__",Json.Serialize(slides).Replace("<","\\u003c"));
  string dir=Path.Combine(Data,"Sessions");Directory.CreateDirectory(dir);
  string file=Path.Combine(dir,Guid.NewGuid().ToString("N")+".html");
  File.WriteAllText(file,html);return file;
 }
 public static void Launch(IEnumerable<Sheet> list){
  try{Process.Start(new ProcessStartInfo(new Uri(Write(list)).AbsoluteUri){UseShellExecute=true});}
  catch(Exception e){MessageBox.Show(e.Message,"Label of Legends");}
 }
 [STAThread] public static void Main(string[] args){
  Application.EnableVisualStyles();
  try{
   using(var mutex=new System.Threading.Mutex(true,"Local\\LabelOfLegendsPublicInstance")){
    if(!mutex.WaitOne(0)){MessageBox.Show(Ui.T("La bibliothèque est déjà ouverte.","The library is already open."));return;}
    LoadSamples();Ui.Load();
    var f=new OptionsForm{Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath),Size=new Size(1110,760),MinimumSize=new Size(960,650),StartPosition=FormStartPosition.CenterScreen,Font=new Font("Segoe UI",10),BackColor=WebStyle.Canvas,ForeColor=WebStyle.Ink,Cursor=HandPointers.Point};
    f.Controls.Add(new SchemaCardsPanel());WebStyle.Apply(f);Application.Run(f);
   }
  }catch(Exception e){MessageBox.Show(e.Message,"Label of Legends");}
 }
}
public sealed partial class SchemaCardsPanel {
 string current="";
 static string Display(string s){return s;}
 void OpenCombined(object sender,EventArgs e){Store.Launch(selection);}
 void Pick(){using(var d=new OpenFileDialog{Filter=Ui.T("PDF, images et HTML NeuroTrain","PDF, images and NeuroTrain HTML")+"|*.pdf;*.png;*.jpg;*.jpeg;*.html;*.htm|Images|*.png;*.jpg;*.jpeg|HTML NeuroTrain|*.html;*.htm|PDF|*.pdf",Multiselect=true})if(d.ShowDialog()==DialogResult.OK)Import(d.FileNames);}
 void Folder(){using(var d=new FolderBrowserDialog())if(d.ShowDialog()==DialogResult.OK)Import(new[]{d.SelectedPath});}
 void EnableImport(){
  AllowDrop=true;
  DragEnter+=delegate(object o,DragEventArgs e){if(e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;};
  DragDrop+=delegate(object o,DragEventArgs e){if(e.Data.GetDataPresent(DataFormats.FileDrop))Import((string[])e.Data.GetData(DataFormats.FileDrop));};
 }
 async void Import(string[] paths){
  if(!Enabled)return;Enabled=false;
  var errors=new List<string>();int added=0;
  try{
   foreach(var input in paths){
    bool dir=Directory.Exists(input);
    foreach(var file in Importer.Files(input)){
     if(!Importer.Accept(file))continue;
     string folder=current;
     if(dir){
      string sub=Path.GetDirectoryName(file).Substring(input.TrimEnd('\\').Length).Trim('\\');
      foreach(var part in (new DirectoryInfo(input).Name+"\\"+sub).Split('\\').Where(p=>p.Length>0)){
       folder=Store.Join(folder,part);if(!Store.Folders.Contains(folder))Store.Folders.Add(folder);
      }
     }
     subtitle.Text=Ui.T("Importation · ","Importing · ")+Path.GetFileName(file);
     try{
      var entry=file.EndsWith(".html",StringComparison.OrdinalIgnoreCase)?Importer.Lookup(file):null;
      if(entry!=null){
       var subject=Directory.GetParent(file).Name;
       if(folder==""||folder.Split('/').Last()!=subject)folder=Store.Join(folder,subject);
       if(!Store.Folders.Contains(folder))Store.Folders.Add(folder);
       folder=Store.Join(folder,entry.ChapterTitle.Replace("/"," – "));
       if(!Store.Folders.Contains(folder))Store.Folders.Add(folder);
      }
      var s=await Task.Run(()=>Importer.Read(file,folder));
      if(s.Note!=null)errors.Add(s.Title+" · "+s.Note);
      Store.Items.Add(s);added++;if(added%20==0)Store.Save();}
     catch(Exception e){errors.Add(Path.GetFileName(file)+" · "+e.Message);}
    }
   }
  }catch(Exception e){errors.Add(e.Message);}
  finally{Enabled=true;Store.Save();Render();}
  subtitle.Text=added+Ui.T(" importé(s) · Vérifiez les légendes avant l’entraînement."," imported · Review the labels before training.");
  if(errors.Count>0)MessageBox.Show(String.Join("\n",errors.Take(10)),Ui.T("Importation","Import"));
 }
 void Organize(){using(var f=new Organizer())if(f.ShowDialog()==DialogResult.OK){Store.Save();selection.RemoveAll(item=>!Store.Items.Contains(item));current="";RefreshTray();}}
 void Render(){
  cards.SuspendLayout();foreach(Control c in cards.Controls.Cast<Control>().ToArray())c.Dispose();
  cards.AutoScrollPosition=Point.Empty;previous.Visible=current!="";previous.Text=Ui.T("← Retour","← Back");
  title.Text=current==""?"Label of Legends":current.Split('/').Last();
  subtitle.Text=current==""?Ui.T("Déposez ici vos PDF, images, exercices HTML NeuroTrain ou dossiers","Drop PDFs, images, NeuroTrain HTML exercises or folders here"):current.Replace("/"," › ");
  string q=filter.Text.Trim();
  foreach(var path in Store.Folders.Where(f=>Store.Parent(f)==current&&f.IndexOf(q,StringComparison.CurrentCultureIgnoreCase)>=0)){
   var dest=path;AddCard(path.Split('/').Last(),Ui.T("Dossier","Folder"),Ui.T("Explorer →","Explore →"),delegate{current=dest;filter.Clear();Render();},"chapterCard");
  }
  foreach(var sheet in Store.Items.Where(s=>s.Folder==current&&s.Title.IndexOf(q,StringComparison.CurrentCultureIgnoreCase)>=0)){
   var item=sheet;
   AddCard(item.Title,"",Ui.T("Lancer l’entraînement →","Start training →"),delegate{Store.Launch(new[]{item});},"sheetCard");
   var card=(TableLayoutPanel)cards.Controls[cards.Controls.Count-1];MakeDraggable(card,item);
   var a=card.GetControlFromPosition(0,1);card.Controls.Remove(a);
   var group=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=Padding.Empty};
   group.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,60));group.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,40));
   a.Text=Ui.T("+ Sélection","+ Select");group.Controls.Add(a,0,0);
   var edit=new WebButton{Text=Ui.T("Vérifier (","Review (")+item.Pages().Sum(p=>p.Marks.Count)+")",Dock=DockStyle.Fill,BackColor=WebStyle.Raised,ForeColor=WebStyle.Purple};
   edit.Click+=delegate{foreach(var page in item.Pages()){using(var r=new Review(page)){if(r.ShowDialog()!=DialogResult.OK)break;Store.Save();}}Render();RefreshTray();};
   group.Controls.Add(edit,1,0);card.Controls.Add(group,0,1);
  }
  if(cards.Controls.Count==0)cards.Controls.Add(new Label{Text=Ui.T("Importez un fichier ou un dossier pour commencer.","Import a file or folder to get started."),AutoSize=true,ForeColor=WebStyle.Muted});
  cards.ResumeLayout();LayoutCards();
 }
}


