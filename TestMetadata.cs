using System;
class Test {
 static void Main(){
 var reply=new System.Collections.Generic.Dictionary<string,object>();
 if(AtlanticRPC.Artwork(false,reply)!="No poster sent")throw new Exception();
 if(!AtlanticRPC.Artwork(true,reply).Contains("no image"))throw new Exception();
 reply["data"]=new System.Collections.Generic.Dictionary<string,object>{{"assets",new System.Collections.Generic.Dictionary<string,object>{{"large_image","mp:external/test"}}}};
 if(!AtlanticRPC.Artwork(true,reply).Contains("returned an image"))throw new Exception();
 var u=new AtlanticRPC.Update{movieId=843,details="In the Mood for Love",state="98 minutes",start=10,end=5923};
 var f=new Metadata.Film{id=843,title=u.details,poster_path="/test.jpg",release_date="2000-01-01"};
 Console.WriteLine(Metadata.Apply(u,f));
 if(u.poster!="https://image.tmdb.org/t/p/w500/test.jpg" || !u.state.StartsWith("2000") || u.start!=10)throw new Exception();
 var tv=new AtlanticRPC.Update{details="Game of Thrones S1E1",state="61 minutes",movieId=1399};
 var show=new Metadata.Film{id=1399,name="Game of Thrones",first_air_date="2011-04-17",poster_path="/show.jpg"};
 Console.WriteLine(Metadata.Apply(tv,show));
 if(tv.state!="2011 • 61 minutes" || tv.poster==null || Metadata.Series(tv.details)!="Game of Thrones")throw new Exception();
 tv.details="Other S02E03";tv.poster=null;
 if(Metadata.Apply(tv,show)!="No unique TV match" || tv.poster!=null)throw new Exception();
 u.details="Other";u.poster=null;
 if(Metadata.Apply(u,f)!="TMDB title mismatch" || u.poster!=null)throw new Exception();
 }
}


