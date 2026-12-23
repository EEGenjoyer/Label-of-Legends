using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Windows.Media.Ocr;
using Windows.Storage;
using Windows.Graphics.Imaging;
static class Importer {
 public class Slide {
  public string title{get;set;} public string image{get;set;}
  public int w{get;set;}public int h{get;set;}public int[] crop{get;set;}
  public int[][] masks{get;set;}public string[][] answers{get;set;}
  public string[] backgrounds{get;set;} public double?[] numeric{get;set;}
  public Extra[] extraMasks{get;set;}public Extra[] erasures{get;set;}
  public string citation{get;set;}public string sourceUrl{get;set;}
 }
 public class Extra {public int[] rect{get;set;}public string bg{get;set;} public int answer{get;set;}}
 public class Entry {public string Path{get;set;}public string ChapterTitle{get;set;}public string CardTitle{get;set;}public int Order{get;set;} public int Chapter{get;set;}}
 public static bool Accept(string path){return new[]{".pdf",".png",".jpg",".jpeg",".html",".htm"}.Contains(Path.GetExtension(path).ToLowerInvariant());}
 public static Entry Lookup(string file){
  var dir=Directory.GetParent(file);
  if(dir.Parent==null)return null;
  var cat=Path.Combine(dir.Parent.FullName,"_Training","schema-catalog.json");
  if(!File.Exists(cat))return null;
  var key=dir.Name+"/"+Path.GetFileName(file);
  return Store.Json.Deserialize<Entry[]>(File.ReadAllText(cat)).FirstOrDefault(e=>string.Equals(e.Path,key,StringComparison.OrdinalIgnoreCase));
 }
 public static string[] Files(string input){
  if(!Directory.Exists(input))return new[]{input};
  var paths=Directory.GetFiles(input,"*",SearchOption.AllDirectories).Where(Accept).Where(p=>!p.Split(Path.DirectorySeparatorChar).Any(d=>d=="_Sessions"||d=="_Training"||d=="_Content")).ToArray();
  var classic=new HashSet<string>(paths.Where(Html).Select(Path.GetDirectoryName),StringComparer.OrdinalIgnoreCase);
  return paths.Where(f=>!(Directory.GetParent(f).Name=="assets"&&classic.Contains(Path.GetDirectoryName(Path.GetDirectoryName(f))))).OrderBy(f=>Path.GetDirectoryName(f)).ThenBy(f=>Html(f)&&Lookup(f)!=null?Lookup(f).Chapter*1000+Lookup(f).Order:int.MaxValue).ToArray();
 }
 static bool Html(string f){return Path.GetExtension(f).StartsWith(".ht",StringComparison.OrdinalIgnoreCase);}
 public static Sheet Read(string file,string folder){
  if(Html(file)){var classic=Classic(file,folder);classic.SourceExtension=Path.GetExtension(file).ToLowerInvariant();return classic;}
  Sheet s;
  if(file.EndsWith(".pdf",StringComparison.OrdinalIgnoreCase))s=Pdf.Import(file,folder,Store.Data);
  else using(var img=Image.FromFile(file)){
   double scale=Math.Min(1,3000.0/Math.Max(img.Width,img.Height));
   using(var bmp=new Bitmap(img,Math.Max(1,(int)(img.Width*scale)),Math.Max(1,(int)(img.Height*scale))))s=Save(bmp,Path.GetFileNameWithoutExtension(file),folder);
  }
  if(s.Marks.Count==0){
   try{Detect(s);}catch(Exception e){s.Note=Ui.T("Reconnaissance indisponible : ","Recognition unavailable: ")+e.Message;}
  }
  s.SourceExtension=Path.GetExtension(file).ToLowerInvariant();
  return s;
 }
 static Sheet Save(Bitmap bmp,string title,string folder){
  string path=Path.Combine(Store.Data,Guid.NewGuid().ToString("N")+".png");
  bmp.Save(path,ImageFormat.Png);
  return new Sheet{Path=path,Title=title,Folder=folder,Width=bmp.Width,Height=bmp.Height};
 }
 static T Wait<T>(object operation){
  var method=typeof(System.WindowsRuntimeSystemExtensions).GetMethods().Single(m=>m.Name=="AsTask"&&m.GetGenericArguments().Length==1&&m.GetParameters().Length==1&&m.GetParameters()[0].ParameterType.Name=="IAsyncOperation`1");
  return ((Task<T>)method.MakeGenericMethod(typeof(T)).Invoke(null,new[]{operation})).GetAwaiter().GetResult();
 }
 static void Detect(Sheet s){
  var lang=OcrEngine.AvailableRecognizerLanguages.FirstOrDefault(l=>l.LanguageTag.StartsWith("fr"));
  var engine=lang==null?OcrEngine.TryCreateFromUserProfileLanguages():OcrEngine.TryCreateFromLanguage(lang);
  if(engine==null)throw new Exception("OCR Windows");
  var file=Wait<StorageFile>(StorageFile.GetFileFromPathAsync(s.Path));
  using(var stream=Wait<Windows.Storage.Streams.IRandomAccessStreamWithContentType>(file.OpenReadAsync())){
   var decoder=Wait<BitmapDecoder>(BitmapDecoder.CreateAsync(stream));
   using(var bmp=Wait<SoftwareBitmap>(decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8,BitmapAlphaMode.Premultiplied))){
    var result=Wait<OcrResult>(engine.RecognizeAsync(bmp));
    foreach(var line in result.Lines){
     Mark m=null;
     foreach(var word in line.Words){
      var r=word.BoundingRect;
      int x=Math.Max(0,(int)r.X-3),y=Math.Max(0,(int)r.Y-3),x2=Math.Min(s.Width,(int)r.Right+3),y2=Math.Min(s.Height,(int)r.Bottom+3);
      if(m==null||x-m.Box[2]>1.35*r.Height){
       m=new Mark{Text=word.Text,Box=new[]{x,y,x2,y2}};s.Marks.Add(m);
      }else{
       m.Text+=" "+word.Text;m.Box[1]=Math.Min(m.Box[1],y);m.Box[2]=Math.Max(m.Box[2],x2);m.Box[3]=Math.Max(m.Box[3],y2);
      }
     }
    }
   }
  }
 }
 static Sheet Classic(string file,string folder){
  string html=File.ReadAllText(file);
  var match=Regex.Match(html,@"const\s+slides\s*=\s*(\[.*?\]);\s*(?:window|const|let)",RegexOptions.Singleline,TimeSpan.FromSeconds(4));
  if(!match.Success)throw new Exception(Ui.T("Format HTML NeuroTrain requis","NeuroTrain HTML required"));
  var slides=Store.Json.Deserialize<Slide[]>(match.Groups[1].Value);
  var pages=new List<Sheet>();
  foreach(var a in slides){
   if(a.answers.Length!=a.masks.Length||a.answers.Any(v=>v==null||v.Length==0))throw new Exception(Ui.T("Légendes invalides","Invalid labels"));
   byte[] bytes;
   if(a.image.StartsWith("data:image/"))bytes=Convert.FromBase64String(a.image.Substring(a.image.IndexOf(',')+1));
   else{
    if(!Regex.IsMatch(a.image,@"^(?:assets/)?[\w .-]+\.(?:png|jpe?g)$",RegexOptions.IgnoreCase))throw new Exception(Ui.T("Image locale requise","Local image required"));
    bytes=File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(file),a.image));
   }
   using(var ms=new MemoryStream(bytes))using(var img=Image.FromStream(ms))using(var bmp=new Bitmap(img,a.w,a.h)){
    if(a.erasures!=null)using(var g=Graphics.FromImage(bmp))foreach(var erase in a.erasures)using(var brush=new SolidBrush(ColorTranslator.FromHtml(erase.bg)))g.FillRectangle(brush,Rectangle.FromLTRB(erase.rect[0],erase.rect[1],erase.rect[2],erase.rect[3]));
    var page=Save(bmp,a.title,folder);page.Crop=a.crop;page.Caption=a.title;page.Credit=(a.citation+" "+a.sourceUrl).Trim();
    for(int i=0;i<a.masks.Length;i++){
     var m=new Mark{Text=a.answers[i][0],Aliases=a.answers[i].Skip(1).ToArray(),Box=a.masks[i],Numeric=a.numeric==null?null:a.numeric[i]};
     if(a.extraMasks!=null)m.Extras=a.extraMasks.Where(e=>e.answer==i).Select(e=>e.rect).ToArray();
     page.Marks.Add(m);
    }
    if(pages.Count==0&&html.Contains("const adultGroups=[[10,18],[19,25],[26,28],[29,30],[31,32]]"))page.Groups=new[]{new[]{10,18},new[]{19,25},new[]{26,28},new[]{29,30},new[]{31,32}};
    if(pages.Count==1&&html.Contains("box([765,65,1021,272])"))page.Blanks=new[]{new[]{765,65,1021,272},new[]{52,398,71,490}};
    pages.Add(page);
   }
  }
  var first=pages.First();first.Others=pages.Skip(1).ToList();
  var entry=Lookup(file);first.Title=entry==null?Path.GetFileNameWithoutExtension(file):entry.CardTitle;
  return first;
 }
}


