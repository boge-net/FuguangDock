using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Threading;
using System.Threading.Tasks;

internal static class GitHubUpdate {
    internal const string Repo="https://github.com/boge-net/FuguangDock/releases";
    const string Latest="https://api.github.com/repos/boge-net/FuguangDock/releases/latest";
    internal static readonly Version Current=Assembly.GetExecutingAssembly().GetName().Version;
    [DataContract] internal sealed class Asset {
        [DataMember] internal string name {get;set;}
        [DataMember] internal string state {get;set;}
        [DataMember] internal string digest {get;set;}
        [DataMember] internal string browser_download_url {get;set;}
        [DataMember] internal long size {get;set;}
        internal string Hash {get{return digest.Substring(7);}}
    }
    [DataContract] internal sealed class Release {
        [DataMember(IsRequired=true)] internal string tag_name {get;set;}
        [DataMember(IsRequired=true)] internal bool draft {get;set;}
        [DataMember(IsRequired=true)] internal bool prerelease {get;set;}
        [DataMember] internal Asset[] assets {get;set;}
        internal Version version;
        internal Asset file,portable;
        internal bool installed;
        internal string Page {get{return Repo+"/tag/"+tag_name;}}
        internal bool Newer {get{return version>Current;}}
        Asset Select(string name){
            var matching=(assets??new Asset[0]).Where(x=>x!=null&&x.name==name).ToArray();
            if(matching.Length!=1)throw new InvalidDataException("发布页暂时缺少对应的更新包，请稍后再试。");
            var a=matching[0];
            if(a.state!="uploaded"||a.size<1||a.size>UpdateFiles.MaxBytes||
                a.browser_download_url!=Repo+"/download/"+tag_name+"/"+name||a.digest==null||
                !a.digest.StartsWith("sha256:",StringComparison.Ordinal)||!UpdateFiles.ValidHash(a.Hash))
                throw new InvalidDataException("发布文件或校验信息不完整，请稍后再试。");
            return a;
        }
        internal void SelectFiles(bool isInstalled){
            installed=isInstalled;
            portable=Select(UpdateFiles.ExeName);
            file=installed?Select(UpdateFiles.Name(true,version)):portable;
        }
    }
    internal static Release Parse(byte[] bytes){
        using(var data=new MemoryStream(bytes,false)){
            var r=(Release)new DataContractJsonSerializer(typeof(Release)).ReadObject(data);
            if(r==null||r.draft||r.prerelease||string.IsNullOrEmpty(r.tag_name)||r.tag_name[0]!='v')
                throw new InvalidDataException("GitHub 暂未提供可用的正式版。");
            r.version=UpdateFiles.ParseVersion(r.tag_name.Substring(1));
            return r;
        }
    }
    internal static bool IsDelivery(Uri uri){
        return uri!=null&&uri.IsAbsoluteUri&&uri.Scheme=="https"&&uri.IsDefaultPort&&string.IsNullOrEmpty(uri.UserInfo)&&
            (uri.Host=="release-assets.githubusercontent.com"||uri.Host=="objects.githubusercontent.com"||uri.Host=="github.com");
    }
    static HttpClient Client(){
        ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
        var handler=new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseDefaultCredentials=false};
        var client=new HttpClient(handler){Timeout=Timeout.InfiniteTimeSpan};
        client.DefaultRequestHeaders.UserAgent.ParseAdd("FuguangDock/"+Current.ToString(3));
        client.DefaultRequestHeaders.CacheControl=new CacheControlHeaderValue{NoCache=true};
        return client;
    }
    static async Task Read(HttpClient client,Uri source,Stream target,long limit,bool binary,
        IProgress<int> progress,CancellationToken token){
        for(int i=0;i<5;i++){
            using(var response=await client.GetAsync(source,HttpCompletionOption.ResponseHeadersRead,token).ConfigureAwait(false)){
                if((int)response.StatusCode>=300&&(int)response.StatusCode<400){
                    var next=response.Headers.Location;
                    if(!binary||!IsDelivery(next))throw new InvalidDataException("更新地址未通过验证。");
                    source=next;continue;
                }
                if((int)response.StatusCode==403||(int)response.StatusCode==429)
                    throw new InvalidDataException("GitHub 暂时限制了请求，请稍后再试。");
                if((int)response.StatusCode!=200)
                    throw new InvalidDataException("GitHub 暂时无法提供更新（HTTP "+(int)response.StatusCode+"）。");
                long? declared=response.Content.Headers.ContentLength;
                if(declared>limit||binary&&declared.HasValue&&declared.Value!=limit)
                    throw new InvalidDataException("下载文件的大小与发布记录不符。");
                using(token.Register(()=>response.Dispose()))
                using(var body=await response.Content.ReadAsStreamAsync().ConfigureAwait(false)){
                    long total=0;int previous=-1;
                    var buffer=new byte[65536];int count;
                    while((count=await body.ReadAsync(buffer,0,buffer.Length,token).ConfigureAwait(false))>0){
                        total+=count;
                        if(total>limit)throw new InvalidDataException("文件超过预期大小。");
                        await target.WriteAsync(buffer,0,count,token).ConfigureAwait(false);
                        int amount=(int)(100*total/limit);
                        if(progress!=null&&amount!=previous){progress.Report(amount);previous=amount;}
                    }
                    if(binary&&total!=limit)throw new InvalidDataException("下载未完成，请重新尝试。");
                }
                return;
            }
        }
        throw new InvalidDataException("下载地址的重定向次数过多。");
    }
    internal static async Task<Release> Check(CancellationToken cancel){
        using(var client=Client())
        using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancel))
        using(var data=new MemoryStream()){
            timeout.CancelAfter(TimeSpan.FromSeconds(25));
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            await Read(client,new Uri(Latest),data,1024*1024,false,null,timeout.Token).ConfigureAwait(false);
            return Parse(data.ToArray());
        }
    }
    internal static async Task Download(Release offer,string stage,IProgress<int> progress,CancellationToken cancel){
        var asset=offer.file;
        if(!offer.Newer||asset==null||!UpdateFiles.IsStage(stage))throw new InvalidOperationException("没有可用的更新。");
        using(var client=Client())
        using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancel)){
            timeout.CancelAfter(TimeSpan.FromMinutes(5));
            string file=Path.Combine(stage,asset.name);
            using(var output=new FileStream(file,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None,65536,true)){
                await Read(client,new Uri(asset.browser_download_url),output,asset.size,true,progress,timeout.Token).ConfigureAwait(false);
                output.Position=0;
                UpdateFiles.Verify(output,asset.Hash);
            }
            cancel.ThrowIfCancellationRequested();
            if(!offer.installed)UpdateFiles.VerifyApp(file,offer.version);
        }
    }
}
