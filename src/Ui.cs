using System;
using System.IO;
using System.Windows.Forms;
static class Ui {
 public static bool English;
 static string Preference {get{return Path.Combine(Store.Data,"language.txt");}}
 public static int Zoom=100;
 public static readonly int[] Choices={75,100,125,150,200};
 static string ZoomPath {get{return Path.Combine(Store.Data,"zoom.txt");}}
 public static void SetZoom(int value){
  if(Array.IndexOf(Choices,value)<0)return;
  try{File.WriteAllText(ZoomPath,value.ToString());Zoom=value;}
  catch(Exception e){MessageBox.Show(e.Message);}
 }
 public static void Load(){
  int value;
  Zoom=File.Exists(ZoomPath)&&int.TryParse(File.ReadAllText(ZoomPath),out value)&&Array.IndexOf(Choices,value)>=0?value:100;
  English=File.Exists(Preference)&&File.ReadAllText(Preference).Trim()=="en";}
 public static bool Toggle(){
  try{File.WriteAllText(Preference,English?"fr":"en");English=!English;return true;}
  catch(Exception e){MessageBox.Show(e.Message);return false;}
 }
 public static string T(string french,string english){return English?english:french;}
 // Translate only static template content, before inserting any user data.
 public static string Template(string html){
  string option="value=\""+(Zoom/100m).ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+"\"";
  html=html.Replace("value=\"1\" selected","value=\"1\"").Replace("<option "+option+">","<option "+option+" selected>");
  if(!English)return html;
  html=html.Replace("lang=\"fr\"","lang=\"en\"");
  html=html.Replace("ENTRAÎNEMENT HORS LIGNE","OFFLINE TRAINING");
  html=html.Replace("Cliquez sur un repère, saisissez votre réponse et validez avec Entrée.","Click a marker, enter your answer and press Enter.");
  html=html.Replace("Choisir un schéma","Choose a diagram");
  html=html.Replace("Vérifier mes réponses","Check my answers");
  html=html.Replace("Afficher la correction","Show answers");
  html=html.Replace("Masquer la correction","Hide answers");
  html=html.Replace("Recommencer l’entraînement ?","Restart training?");
  html=html.Replace("Recommencer","Retry");
  html=html.Replace("Score : à calculer","Score: pending");
  html=html.Replace("Score :","Score:");
  html=html.Replace("Nombre de légendes renseignées","Number of labels completed");
  html=html.Replace("1 point par bonne réponse · Accents et majuscules indifférents.","1 point per correct answer · Accents and capitalization are ignored.");
  html=html.Replace("Taille de la figure","Figure size");
  html=html.Replace("Usage local et hors connexion. Les réponses restent dans cette session.","Offline practice. Answers stay in this session.");
  html=html.Replace("Votre légende","Your answer");
  html=html.Replace("Annuler","Cancel");
  html=html.Replace("Enregistrer","Save");
  html=html.Replace("Les réponses enregistrées et le score seront effacés.","Your answers and score will be cleared.");
  html=html.Replace("Conserver mes réponses","Keep my answers");
  html=html.Replace("Schéma du cours à légender ; les légendes sont remplacées par des repères cliquables.","Diagram with clickable markers in place of labels.");
  html=html.Replace("Repère","Marker");
  html=html.Replace("à compléter","unanswered");
  html=html.Replace("Compléter le repère","Complete marker");
  html=html.Replace("légendes renseignées","labels completed");
  html=html.Replace(" sur ${slides.length}"," of ${slides.length}");
  html=html.Replace("Cette figure :","This figure:");
  html=html.Replace("bonnes réponses.","correct answers.");
  html=html.Replace("Vert : correct. Orange : réponse à revoir ou manquante. Les réponses non renseignées valent 0 point.","Green: correct. Orange: incorrect or missing. Unanswered questions score zero.");
  html=html.Replace("à revoir","to review");
  html=html.Replace("Réponse ","Answer ");
  html=html.Replace(" enregistrée."," saved.");
  html=html.Replace("Toutes les réponses ont été vérifiées. Le score porte sur toute la session.","All answers checked. The score covers the whole session.");
  html=html.Replace("Nouvel entraînement prêt.","Ready for another attempt.");
  return html;
 }
}
