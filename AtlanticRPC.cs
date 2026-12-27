using System;
using System.IO;
using System.IO.Pipes;
using System.Diagnostics;
using System.Text;
using System.Web.Script.Serialization;
using System.Collections.Generic;

class AtlanticRPC {
 const string Id="1586719096266035212";
 static JavaScriptSerializer json=new JavaScriptSerializer();
 static NamedPipeClientStream pipe;
 static BinaryReader reader;
 static BinaryWriter writer;
 static string Read(BinaryReader input){
   int n=input.ReadInt32();
   if(n<1 || n>1048576) throw new InvalidDataException();
   byte[] bytes=input.ReadBytes(n);
   if(bytes.Length!=n) throw new EndOfStreamException();
   return Encoding.UTF8.GetString(bytes);
 }
 static void Write(BinaryWriter output,object value){
   byte[] bytes=Encoding.UTF8.GetBytes(json.Serialize(value));
   output.Write(bytes.Length); output.Write(bytes); output.Flush();
 }
 static void Send(int op,object value){writer.Write(op); Write(writer,value);}
 static Dictionary<string,object> WaitFor(string nonce){
   while(true){
     int op=reader.ReadInt32();
     var msg=json.Deserialize<Dictionary<string,object>>(Read(reader));
     if(op==3){Send(4,msg);continue;}
     object evt,token;
     msg.TryGetValue("evt",out evt);
     if(op==1 && "ERROR".Equals(evt) && nonce!=null)throw new InvalidOperationException("Activity declined");
     if(op==2 || "ERROR".Equals(evt)) throw new IOException("Discord rejected the request: "+json.Serialize(msg));
     if(nonce==null ? "READY".Equals(evt) : msg.TryGetValue("nonce",out token) && nonce.Equals(token)) return msg;
   }
 }
 static void Connect(){
   for(int i=0;i<10;i++){
     pipe=new NamedPipeClientStream(".","discord-ipc-"+i,PipeDirection.InOut);
     try{pipe.Connect(150);}catch(TimeoutException){pipe.Dispose();continue;}
     reader=new BinaryReader(pipe); writer=new BinaryWriter(pipe);
     Send(0,new {v=1,client_id=Id}); WaitFor(null); return;
   }
   throw new IOException("Open Discord desktop and try again.");
 }
 public class Update {public int serial{get;set;} public int movieId{get;set;} public string details{get;set;} public string state{get;set;} public long start{get;set;} public long end{get;set;} public string poster{get;set;} public bool clear{get;set;}}
 public static string Artwork(bool sent, Dictionary<string,object> reply){
   if(!sent)return "No poster sent";
   object data,assets,image;
   if(reply.TryGetValue("data",out data) && data is Dictionary<string,object> &&
      ((Dictionary<string,object>)data).TryGetValue("assets",out assets) && assets is Dictionary<string,object> &&
      ((Dictionary<string,object>)assets).TryGetValue("large_image",out image) && !String.IsNullOrEmpty(image as string))
     return "Poster sent; Discord returned an image";
   return "Poster sent; no image in Discord reply";
 }
 static string Set(Update u){
   var a=new Dictionary<string,object>();
   if(!u.clear){
     if(u.start>0 && u.end>u.start) a["timestamps"]=new {start=u.start,end=u.end};
     if(u.poster!=null && u.poster.StartsWith("https://image.tmdb.org/t/p/",StringComparison.Ordinal))
     {
       var assets=new Dictionary<string,string>{{"large_image",u.poster},{"large_text",u.details}};
       if(u.start>0 && u.end>u.start){
         assets["small_image"]="https://cdn.jsdelivr.net/gh/google/material-design-icons@3.0.1/av/2x_web/ic_play_arrow_white_48dp.png";
         assets["small_text"]="Playing";
       }
       a["assets"]=assets;
     }
     if(u.movieId>0 || Metadata.Series(u.details)!=null || u.start>0)
       a["name"]=Metadata.Series(u.details)??u.details;
     a["type"]=3; a["status_display_type"]=2;
     if(String.IsNullOrWhiteSpace(u.details)||u.details.Length>128) throw new InvalidDataException("Invalid details");
     a["details"]=u.details=="Browsing Atlantic" ? "Browsing Movies" : u.details;
     if(!String.IsNullOrWhiteSpace(u.state) && u.state.Length<=128) a["state"]=u.state;
   }
   string nonce=Guid.NewGuid().ToString();
   Send(1,new {cmd="SET_ACTIVITY",args=new {pid=Process.GetCurrentProcess().Id,activity=u.clear?null:a},nonce});
   try{return Artwork(a.ContainsKey("assets"),WaitFor(nonce));}
   catch(InvalidOperationException){
     if(u.clear || !a.ContainsKey("name"))throw;
     a.Remove("name");
     if(a.ContainsKey("assets")){
       var assets=(Dictionary<string,string>)a["assets"];
       assets.Remove("small_image");assets.Remove("small_text");
     }
     nonce=Guid.NewGuid().ToString();
     Send(1,new {cmd="SET_ACTIVITY",args=new {pid=Process.GetCurrentProcess().Id,activity=a},nonce});
     try{return Artwork(a.ContainsKey("assets"),WaitFor(nonce));}
     catch(InvalidOperationException){
       if(!a.Remove("assets"))throw;
       nonce=Guid.NewGuid().ToString();
       Send(1,new {cmd="SET_ACTIVITY",args=new {pid=Process.GetCurrentProcess().Id,activity=a},nonce});
       WaitFor(nonce);
       return "Discord rejected artwork; sent text only";
     }
   }
 }
 static int Main(string[] args){
   bool native=args.Length>0 && args[0].StartsWith("chrome-extension://");
   try{
     if(args.Length==1 && args[0]=="--setup")return Metadata.Setup();
     Connect();
     if(native){
       var input=new BinaryReader(Console.OpenStandardInput());
       var output=new BinaryWriter(Console.OpenStandardOutput());
       while(true){
         string line;
         try{line=Read(input);}catch(EndOfStreamException){break;}
         var update=json.Deserialize<Update>(line); var info=Metadata.Enrich(update); var status=Set(update); Write(output,new {ok=true,info=info,artwork=status,serial=update.serial,retrySeconds=Metadata.RetrySeconds});
       }
     }else{
       Console.WriteLine("Discord connected. Atlantic "+Id);
       if(args.Length==0){
         Console.WriteLine("Press Enter to show Browsing Movies on your profile, or close to cancel.");
         if(Console.ReadLine()!=null){
           Set(new Update{details="Browsing Movies"});
           Console.WriteLine("Activity accepted. Press Enter to clear and exit.");
           Console.ReadLine(); Set(new Update{clear=true});
         }
       }
     }
     return 0;
   }catch(Exception ex){Console.Error.WriteLine(ex.Message);if(args.Length==0) Console.ReadLine();return 1;}
   finally{if(pipe!=null)pipe.Dispose();}
 }
}







