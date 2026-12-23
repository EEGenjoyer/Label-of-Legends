using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;
class ToolWindow:Form {
 protected FlowLayoutPanel bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=54};
 protected ToolWindow(){
  Size=new Size(1100,760);MinimumSize=new Size(820,550);BackColor=WebStyle.Canvas;ForeColor=WebStyle.Ink;Font=new Font("Segoe UI",10);Cursor=HandPointers.Point;StartPosition=FormStartPosition.CenterParent;
  Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 }
 protected void Btn(string text,Action action,bool primary=false){
  var b=new WebButton{Text=text,AutoSize=true,Padding=new Padding(8,5,8,5),BackColor=primary?WebStyle.Cyan:WebStyle.Raised,ForeColor=primary?WebStyle.Canvas:WebStyle.Ink};
  b.Click+=delegate{action();};bar.Controls.Add(b);
 }
 protected string Ask(string caption,string value){
  using(var f=new Form{Text=caption,Size=new Size(450,154),BackColor=BackColor,Font=Font,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog}){
   var field=new TextBox{Text=value,Left=14,Top=14,Width=398,BackColor=WebStyle.Raised,ForeColor=WebStyle.Ink,Cursor=Cursors.IBeam};
   var ok=new WebButton{Text="OK",DialogResult=DialogResult.OK,Left=310,Top=55,Width=100,Height=36,BackColor=WebStyle.Cyan,ForeColor=WebStyle.Canvas};
   f.Controls.Add(field);f.Controls.Add(ok);f.AcceptButton=ok;
   return f.ShowDialog()==DialogResult.OK?field.Text.Trim():null;
  }
 }
}
class Review:ToolWindow {
 PictureBox view=new PictureBox{SizeMode=PictureBoxSizeMode.StretchImage,Cursor=Cursors.Cross};
 List<Mark> marks;Sheet sheet;Point start;Rectangle drag;
 public Review(Sheet s){
  sheet=s;marks=Store.Json.Deserialize<List<Mark>>(Store.Json.Serialize(s.Marks));
  Text=Ui.T("Vérifier · Cliquez pour modifier, clic droit pour retirer, tracez un rectangle pour ajouter","Review · Click to edit, right-click to remove, draw a rectangle to add");
  var panel=new Panel{AutoScroll=true,Dock=DockStyle.Fill};
  view.Image=Image.FromFile(s.Path);view.Size=new Size(990,Math.Max(1,990*s.Height/s.Width));
  panel.Controls.Add(view);Controls.Add(panel);Controls.Add(bar);
  Btn(Ui.T("Enregistrer","Save"),delegate{if(s.Marks.Count!=marks.Count)s.Groups=null;s.Marks=marks;DialogResult=DialogResult.OK;},true);
  Btn(Ui.T("Annuler","Cancel"),delegate{Close();});Btn(Ui.T("Agrandir","Zoom in"),delegate{Zoom(1.25);});Btn(Ui.T("Réduire","Zoom out"),delegate{Zoom(.8);});
  bar.Controls.Add(new Label{AutoSize=true,Text=Ui.T("Clic droit pour retirer · Dessinez pour ajouter","Right-click to remove · Draw to add"),Padding=new Padding(5,12,0,0)});
  view.Paint+=delegate(object sender,PaintEventArgs e){
   using(var fill=new SolidBrush(Color.FromArgb(65,99,44,199)))using(var line=new Pen(Color.BlueViolet,2))
    foreach(var m in marks){var r=Rect(m);e.Graphics.FillRectangle(fill,r);e.Graphics.DrawRectangle(line,r);}
   if(!drag.IsEmpty)e.Graphics.DrawRectangle(Pens.DeepSkyBlue,drag);
  };
  view.MouseDown+=delegate(object sender,MouseEventArgs e){start=e.Location;drag=Rectangle.Empty;};
  view.MouseMove+=delegate(object sender,MouseEventArgs e){if(e.Button==MouseButtons.Left){drag=BoundsOf(e.Location);view.Invalidate();}};
  view.MouseUp+=delegate(object sender,MouseEventArgs e){
   var r=BoundsOf(e.Location);drag=Rectangle.Empty;view.Invalidate();
   if(e.Button==MouseButtons.Left&&r.Width>4&&r.Height>4){
    string value=Ask(Ui.T("Nouvelle légende","New label"),"");
    if(!String.IsNullOrEmpty(value))marks.Add(new Mark{Text=value,Box=new[]{r.Left*s.Width/view.Width,r.Top*s.Height/view.Height,r.Right*s.Width/view.Width,r.Bottom*s.Height/view.Height}});
   }else{
    var mark=marks.LastOrDefault(m=>Rect(m).Contains(start));if(mark==null)return;
    if(e.Button==MouseButtons.Right)marks.Remove(mark);
    else{var value=Ask(Ui.T("Légende","Label"),mark.Text);if(!String.IsNullOrEmpty(value)&&value!=mark.Text){mark.Text=value;mark.Numeric=null;mark.Aliases=null;}}
   }
   view.Invalidate();
  };
 }
 Rectangle BoundsOf(Point p){return Rectangle.Intersect(view.ClientRectangle,Rectangle.FromLTRB(Math.Min(p.X,start.X),Math.Min(p.Y,start.Y),Math.Max(p.X,start.X),Math.Max(p.Y,start.Y)));}
 void Zoom(double factor){int w=Math.Max(300,Math.Min(4000,(int)(view.Width*factor)));view.Size=new Size(w,Math.Max(1,w*sheet.Height/sheet.Width));}
 Rectangle Rect(Mark m){var b=m.Box;return Rectangle.FromLTRB(b[0]*view.Width/sheet.Width,b[1]*view.Height/sheet.Height,b[2]*view.Width/sheet.Width,b[3]*view.Height/sheet.Height);}
 protected override void Dispose(bool disposing){if(disposing&&view.Image!=null)view.Image.Dispose();base.Dispose(disposing);}
}
class Organizer:ToolWindow {
 TreeView tree=new TreeView{Dock=DockStyle.Fill,BackColor=WebStyle.PanelColor,ForeColor=WebStyle.Ink,AllowDrop=true,HideSelection=false,ItemHeight=30,CheckBoxes=true};
 TreeNode root=new TreeNode("Label of Legends");
 readonly ImageList icons=new ImageList{ColorDepth=ColorDepth.Depth32Bit,ImageSize=new Size(22,22)};
 static string Suffix(Sheet s){return String.IsNullOrEmpty(s.SourceExtension)?Ui.T("  ·  copie .png","  ·  .png copy"):s.SourceExtension;}
 static int Kind(Sheet s){
  switch(s.SourceExtension){case ".pdf":return 2;case ".html":case ".htm":return 3;default:return 1;}
 }
 static string TitleOnly(TreeNode n){
  if(n.Tag==null)return n.Text;
  var suffix=Suffix(Store.Items.First(s=>s.Path==(string)n.Tag));
  return n.Text.EndsWith(suffix,StringComparison.OrdinalIgnoreCase)?n.Text.Substring(0,n.Text.Length-suffix.Length):n.Text;
 }
 protected override void Dispose(bool disposing){if(disposing)icons.Dispose();base.Dispose(disposing);}
 public Organizer(){
  Text=Ui.T("Organisation · Cochez plusieurs éléments, puis glissez-les dans un dossier","Organization · Check multiple items and drag them into a folder");
  foreach(string key in new[]{"folder","file-image","file-text","file-code"}){
   using(var img=Image.FromFile(System.IO.Path.Combine(Store.Root,"_Training","assets",key+".png")))icons.Images.Add(new Bitmap(img));
  }
  tree.ImageList=icons;tree.ImageIndex=tree.SelectedImageIndex=0;
  Controls.Add(tree);Controls.Add(bar);tree.Nodes.Add(root);root.Expand();
  foreach(var path in Store.Folders.OrderBy(f=>f.Split('/').Length))Find(root,Store.Parent(path)).Nodes.Add(new TreeNode(path.Split('/').Last()));
  foreach(var s in Store.Items)Find(root,s.Folder).Nodes.Add(new TreeNode(s.Title+Suffix(s),Kind(s),Kind(s)){Tag=s.Path});
  root.Expand();tree.SelectedNode=root;
  Btn(Ui.T("Nouveau dossier","New folder"),delegate{
   var n=tree.SelectedNode??root;if(n.Tag!=null)n=n.Parent;
   var name=Ask(Ui.T("Nom du dossier","Folder name"),"");if(!Valid(n,name,null))return;
   Remember();tree.SelectedNode=n.Nodes.Add(name);n.Expand();
  });
  Btn(Ui.T("Renommer","Rename"),delegate{
   var n=tree.SelectedNode;if(n==null||n==root)return;
   var name=Ask(Ui.T("Nouveau nom","New name"),TitleOnly(n));if(!Valid(n.Parent,name,n))return;
   Remember();
   if(n.Tag!=null){
    string suffix=Suffix(Store.Items.First(s=>s.Path==(string)n.Tag));
    if(!name.EndsWith(suffix,StringComparison.OrdinalIgnoreCase))name+=suffix;
   }
   n.Text=name;
  });
  Btn("↑",delegate{Shift(-1);});Btn("↓",delegate{Shift(1);});
  Btn(Ui.T("Supprimer","Delete"),ConfirmRemoval);
  tree.KeyDown+=delegate(object sender,KeyEventArgs e){
   if(e.KeyCode==Keys.Delete){e.SuppressKeyPress=true;ConfirmRemoval();}
   else if(e.Control&&e.KeyCode==Keys.Z){e.SuppressKeyPress=true;Undo();}
  };
  tree.BeforeCheck+=delegate(object sender,TreeViewCancelEventArgs e){if(e.Node==root)e.Cancel=true;};
  Btn(Ui.T("Annuler action","Undo"),Undo);
  Btn(Ui.T("Enregistrer","Save"),delegate{
   var ordered=new List<Sheet>();Store.Folders.Clear();Commit(root,"",ordered);Store.Items=ordered;DialogResult=DialogResult.OK;
  },true);
  tree.ItemDrag+=delegate(object sender,ItemDragEventArgs e){
   var n=(TreeNode)e.Item;if(n!=root)tree.DoDragDrop(n,DragDropEffects.Move);
  };
  tree.DragOver+=delegate(object sender,DragEventArgs e){
   var n=tree.GetNodeAt(tree.PointToClient(new Point(e.X,e.Y)));if(n!=null){tree.SelectedNode=n;e.Effect=DragDropEffects.Move;}
  };
  tree.DragDrop+=delegate(object sender,DragEventArgs e){
   var p=tree.PointToClient(new Point(e.X,e.Y));var target=tree.GetNodeAt(p);
   var src=e.Data.GetData(typeof(TreeNode)) as TreeNode;if(target==null||src==null)return;
   var list=src.Checked?All(root).Where(n=>n.Checked&&!AncestorChecked(n)).ToList():new List<TreeNode>{src};
   bool beside=target!=root&&(target.Tag!=null||p.Y-target.Bounds.Top<7||target.Bounds.Bottom-p.Y<7);
   var dest=beside?target.Parent:target;
   if(list.Contains(target)||list.Any(n=>n==dest||All(n).Contains(dest)))return;
   var names=dest.Nodes.Cast<TreeNode>().Except(list).Concat(list).Where(n=>n.Tag==null).Select(n=>n.Text).ToList();
   if(names.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=names.Count)return;
   Remember();foreach(var n in list)n.Remove();
   int at=beside?target.Index+(p.Y>target.Bounds.Top+15?1:0):dest.Nodes.Count;
   foreach(var n in list){n.Checked=false;dest.Nodes.Insert(at++,n);}dest.Expand();
  };
 }
 public Organizer(bool unused):this(){}
 bool Valid(TreeNode parent,string name,TreeNode old){return !String.IsNullOrWhiteSpace(name)&&!name.Contains("/")&&!parent.Nodes.Cast<TreeNode>().Any(n=>n!=old&&n.Tag==null&&String.Equals(n.Text,name,StringComparison.OrdinalIgnoreCase));}
 TreeNode Find(TreeNode n,string path){foreach(string part in path.Split('/').Where(x=>x!=""))n=n.Nodes.Cast<TreeNode>().First(x=>x.Text==part);return n;}
 IEnumerable<TreeNode> All(TreeNode n){foreach(TreeNode c in n.Nodes){yield return c;foreach(var d in All(c))yield return d;}}
 bool AncestorChecked(TreeNode n){return n.Parent!=root&&(n.Parent.Checked||AncestorChecked(n.Parent));}
 List<TreeNode> RemovalTargets(){
  var nodes=All(root).Where(n=>n.Checked&&!AncestorChecked(n)).ToList();
  if(nodes.Count==0&&tree.SelectedNode!=null&&tree.SelectedNode!=root)nodes.Add(tree.SelectedNode);
  return nodes;
 }
 void ConfirmRemoval(){
  var targets=RemovalTargets();
  if(targets.Count==0){MessageBox.Show(this,Ui.T("Sélectionnez un dossier ou un schéma.","Select a folder or diagram."),Ui.T("Organisation","Organization"));return;}
  var affected=targets.SelectMany(n=>new[]{n}.Concat(All(n))).ToList();
  int folders=affected.Count(n=>n.Tag==null);
  string names=String.Join("\n",targets.Take(5).Select(n=>"• "+n.FullPath))+(targets.Count>5?"\n…":"");
  string message=Ui.T("Retirer de la bibliothèque ","Remove from library: ")+folders+Ui.T(" dossier(s) et "," folder(s) and ")+(affected.Count-folders)+Ui.T(" schéma(s), contenu des dossiers compris ?\n\n"," diagram(s), including folder contents?\n\n")+names+Ui.T("\n\nLes fichiers originaux seront conservés. Vous pouvez annuler avant d’enregistrer.","\n\nOriginal files will be kept. You can undo before saving.");
  if(MessageBox.Show(this,message,Ui.T("Supprimer de la bibliothèque","Remove from library"),MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes)RemoveSelected();
 }
 void RemoveSelected(){
  var targets=RemovalTargets();if(targets.Count==0)return;
  var parent=targets[0].Parent;
  Remember();
  foreach(var node in targets)node.Remove();
  tree.SelectedNode=parent;tree.Focus();
 }
 Stack<TreeNode> snapshots=new Stack<TreeNode>();
 void Remember(){snapshots.Push((TreeNode)root.Clone());}
 void Undo(){if(snapshots.Count==0)return;tree.Nodes.Clear();root=snapshots.Pop();tree.Nodes.Add(root);root.ExpandAll();tree.SelectedNode=root;}
 void Shift(int d){var n=tree.SelectedNode;if(n==null||n==root)return;var parent=n.Parent;int i=n.Index+d;if(i<0||i>=parent.Nodes.Count)return;Remember();n.Remove();parent.Nodes.Insert(i,n);tree.SelectedNode=n;}
 void Commit(TreeNode parent,string path,List<Sheet> ordered){
  foreach(TreeNode n in parent.Nodes){
   if(n.Tag==null){string sub=Store.Join(path,n.Text);Store.Folders.Add(sub);Commit(n,sub,ordered);}
   else{var sheet=Store.Items.First(s=>s.Path==(string)n.Tag);sheet.Title=TitleOnly(n);sheet.Folder=path;ordered.Add(sheet);}
  }
 }
}

