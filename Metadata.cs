using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Collections.Generic;

static class Metadata {
 static string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MoviePresence","tmdb.bin");
 public class Film {
   public int id {get;set;}
      public string name {get;set;}
   public string original_name {get;set;}
   public string first_air_date {get;set;}
   public string title {get;set;}
   public string original_title {get;set;}
   public string release_date {get;set;}
   public string poster_path {get;set;}
 }
 public class Results {public Film[] results{get;set;}}
 static Dictionary<string,Film> cache=new Dictionary<string,Film>();
 public static string Series(string details){
   var m=Regex.Match(details??"",@"^(.+?)\s+[-–—]?\s*S\d{1,3}\s*E\d{1,4}\b",RegexOptions.IgnoreCase);
   return m.Success?m.Groups[1].Value.Trim():null;
 }
 class Failure {public DateTime until; public string reason;}
 static Dictionary<string,Failure> failures=new Dictionary<string,Failure>();
 public static int RetrySeconds;
 static T Request<T>(string route,string key){
   ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
   var req=(HttpWebRequest)WebRequest.Create("https://api.themoviedb.org/3/"+route+"api_key="+Uri.EscapeDataString(key));
   req.AllowAutoRedirect=false;
   req.UserAgent="MoviePresence/1.0"; req.Timeout=req.ReadWriteTimeout=8000;
   using(var response=req.GetResponse())
   using(var reader=new StreamReader(response.GetResponseStream())){
     return new JavaScriptSerializer().Deserialize<T>(reader.ReadToEnd());
   }
 }
 static Film Fetch(int id,string key){
   var f=Request<Film>("movie/"+id+"?",key);
   if(f==null || f.id!=id)throw new InvalidDataException();
   return f;
 }
 static bool Matches(Film f,string title){
   return Norm(title)!="" && (Norm(f.name)==Norm(title)||Norm(f.original_name)==Norm(title));
 }
 static Film Show(int id,string title,string key){
   if(id>0){
     try{
       var f=Request<Film>("tv/"+id+"?",key);
       if(f!=null && f.id==id && Matches(f,title))return f;
     }catch(WebException e){
       var r=e.Response as HttpWebResponse;
       if(r==null || r.StatusCode!=HttpStatusCode.NotFound)throw;
     }
   }
   var list=Request<Results>("search/tv?query="+Uri.EscapeDataString(title)+"&",key);
   Film match=null;
   foreach(var item in list.results){
     if(!Matches(item,title))continue;
     if(match!=null)return null;
     match=item;
   }
   return match;
 }
 static string Norm(string s){return Regex.Replace((s??"").ToLowerInvariant(),@"[^\p{L}\p{N}]","");}
 public static string Apply(AtlanticRPC.Update u,Film f){
   string series=Series(u.details);
   if(series!=null){
     if(f==null || !Matches(f,series))return "No unique TV match";
     f.release_date=f.first_air_date;
   }else if(f.id!=u.movieId || Norm(u.details).Length==0 || (Norm(f.title)!=Norm(u.details) && Norm(f.original_title)!=Norm(u.details)))return "TMDB title mismatch";
   if(Regex.IsMatch(f.poster_path??"",@"^/[\w-]+\.(jpg|png|webp)$"))u.poster="https://image.tmdb.org/t/p/w500"+f.poster_path;
   if(Regex.IsMatch(f.release_date??"",@"^\d{4}-") && !Regex.IsMatch(u.state??"",@"^\d{4}\b"))
     u.state=f.release_date.Substring(0,4)+(String.IsNullOrEmpty(u.state)?"":" • "+u.state);
   return (u.state??"")+(u.poster==null?" | No poster":" | Poster");
 }
 public static string Enrich(AtlanticRPC.Update u){
   RetrySeconds=0; var series=Series(u.details);
   if((series==null && u.movieId<=0) || u.clear)return null;
   string index=series==null?"movie:"+u.movieId:"tv:"+u.movieId+":"+Norm(series);
   try{
     Film f;
     if(!cache.TryGetValue(index,out f)){
       Failure failure;
       if(failures.TryGetValue(index,out failure) && failure.until>DateTime.UtcNow){
         RetrySeconds=Math.Max(1,(int)Math.Ceiling((failure.until-DateTime.UtcNow).TotalSeconds));
         return failure.reason;
       }
       failures.Remove(index);
       var key=ProtectedData.Unprotect(File.ReadAllBytes(file),null,DataProtectionScope.CurrentUser);
       f=series==null?Fetch(u.movieId,Encoding.ASCII.GetString(key)):Show(u.movieId,series,Encoding.ASCII.GetString(key));
       cache[index]=f;
     }
     return Apply(u,f);
   }catch(FileNotFoundException){return "Run Setup-TMDB.cmd";}
   catch(CryptographicException){return "Key unreadable; rerun Setup-TMDB.cmd";}
   catch(WebException e){

     var response=e.Response as HttpWebResponse;
     int code=response==null?0:(int)response.StatusCode;
     string reason="TMDB "+(response==null?e.Status.ToString():code+" "+response.StatusCode);
     if(response!=null)response.Dispose();
     if(code==401)return reason+" - rerun Setup-TMDB.cmd";
     if(code==0 || code==429 || code==408 || code>=500){
       RetrySeconds=code==429?60:30;
       failures[index]=new Failure{until=DateTime.UtcNow.AddSeconds(RetrySeconds),reason=reason};
     }
     return reason;
   }catch{return "TMDB lookup failed";}
 }
 public static int Setup(){
   Console.Write("Paste TMDB v3 API key (hidden), then press Enter: ");
   string s="";
   while(true){
     var k=Console.ReadKey(true);
     if(k.Key==ConsoleKey.Escape)return 1;
     if(k.Key==ConsoleKey.Enter)break;
     if(k.Key==ConsoleKey.Backspace){if(s.Length>0)s=s.Substring(0,s.Length-1);}
     else if(!Char.IsControl(k.KeyChar))s+=k.KeyChar;
   }
   Console.WriteLine();
   s=s.Trim();
   if(!Regex.IsMatch(s,"^[a-fA-F0-9]{32}$")){Console.WriteLine("Expected a 32-character v3 key.");return 1;}
   try{
     var f=Fetch(843,s);
     var bytes=ProtectedData.Protect(Encoding.ASCII.GetBytes(s),null,DataProtectionScope.CurrentUser);
     Directory.CreateDirectory(Path.GetDirectoryName(file));
     File.WriteAllBytes(file,bytes);
     Console.WriteLine("Saved. TMDB returned "+f.title+" ("+f.release_date+").");
     return 0;
   }catch(WebException ex){
     var response=ex.Response as HttpWebResponse;
     Console.WriteLine("Key not saved. TMDB: "+(response==null?ex.Status.ToString():response.StatusCode.ToString()));
   }catch{Console.WriteLine("Could not verify or save key.");}
   return 1;
 }
}



