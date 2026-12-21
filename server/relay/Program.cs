// SPDX-License-Identifier: GPL-2.0-only
// FEAT-RT-263. Pair two outbound streams. No arbitrary network targets or game credentials.
using System.Collections.Concurrent;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Channels;

internal static class Program
{
    sealed class Room
    {
        public readonly Channel<string> Offers = Channel.CreateBounded<string>(32);
        public readonly CancellationTokenSource End = new();
        public int Count;
    }
    sealed class Offer
    {
        public readonly TaskCompletionSource<Stream> Host = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public readonly TaskCompletionSource Done = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
    static readonly ConcurrentDictionary<string,Room> Rooms = new();
    static readonly ConcurrentDictionary<string,Offer> Offers = new();
    static readonly SemaphoreSlim Capacity = new(192);
    static string Id() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16));

    static async Task<string> Read(Stream stream,CancellationToken ct)
    {
        byte[] buf=new byte[80];
        for(int i=0;i<buf.Length;i++){
            await stream.ReadExactlyAsync(buf.AsMemory(i,1),ct);
            if(buf[i]==10)return Encoding.ASCII.GetString(buf,0,i);
            if(buf[i]<32 || buf[i]>126)break;
        }
        throw new IOException("Invalid header");
    }
    static ValueTask Write(Stream s,string line,CancellationToken ct) =>
        s.WriteAsync(Encoding.ASCII.GetBytes(line+"\n"),ct);

    static async Task Control(Stream s,CancellationToken ct)
    {
        string key=Id();
        var room=new Room();
        if(!Rooms.TryAdd(key,room))return;
        try{
            await Write(s,"ROOM "+key,ct);
            var read=Read(s,ct);
            var next=room.Offers.Reader.ReadAsync(ct).AsTask();
            var timer=Task.Delay(15000,ct);
            while(!ct.IsCancellationRequested){
                var task=await Task.WhenAny(next,read,timer);
                if(task==read){
                    if(await read!="PONG")return;
                    read=Read(s,ct);
                }else if(task==next){
                    var id=await next;
                    if(Offers.ContainsKey(id))await Write(s,"OPEN "+id,ct);
                    next=room.Offers.Reader.ReadAsync(ct).AsTask();
                }else{
                    await Write(s,"PING",ct);
                    if(await read.WaitAsync(TimeSpan.FromSeconds(12),ct)!="PONG")return;
                    read=Read(s,ct);
                    timer=Task.Delay(15000,ct);
                }
            }
        }finally{
            Rooms.TryRemove(key,out _);
            room.Offers.Writer.TryComplete();
            room.End.Cancel();
        }
    }
    static async Task Guest(Stream guest,Room room,CancellationToken stop)
    {
        if(Interlocked.Increment(ref room.Count)>40){Interlocked.Decrement(ref room.Count);return;}
        var offer=new Offer();
        string id=Id();
        using var lifetime=CancellationTokenSource.CreateLinkedTokenSource(stop,room.End.Token);
        var ct=lifetime.Token;
        try{
            if(!Offers.TryAdd(id,offer) || !room.Offers.Writer.TryWrite(id))return;
            var host=await offer.Host.Task.WaitAsync(TimeSpan.FromSeconds(10),ct);
            await Write(guest,"PAIRED",ct);
            var up=guest.CopyToAsync(host,16384,ct);
            var down=host.CopyToAsync(guest,16384,ct);
            await Task.WhenAny(up,down);
            lifetime.Cancel();
            await Task.WhenAll(up,down);
        }finally{
            Offers.TryRemove(id,out _);
            offer.Done.TrySetResult();
            Interlocked.Decrement(ref room.Count);
        }
    }
    static async Task Client(TcpClient tcp,X509Certificate2 cert)
    {
        using(tcp)
        using(var s=new SslStream(tcp.GetStream()))
        using(var limit=new CancellationTokenSource(TimeSpan.FromSeconds(10))){
            var ct=limit.Token;
            try{
                tcp.NoDelay=true;
                await s.AuthenticateAsServerAsync(new SslServerAuthenticationOptions{
                    ServerCertificate=cert,EnabledSslProtocols=SslProtocols.Tls12|SslProtocols.Tls13},ct);
                string command=await Read(s,ct);
                limit.CancelAfter(TimeSpan.FromHours(6));
                if(command=="HOST")await Control(s,ct);
                else if(command.StartsWith("JOIN ") && Rooms.TryGetValue(command[5..],out var room))
                    await Guest(s,room,ct);
                else if(command.StartsWith("LINK ") && Offers.TryRemove(command[5..],out var offer)){
                    await Write(s,"PAIRED",ct);
                    offer.Host.TrySetResult(s);
                    await offer.Done.Task.WaitAsync(ct);
                }else await Write(s,"UNAVAILABLE",ct);
            }catch(Exception ex) when(ex is IOException or SocketException or AuthenticationException or OperationCanceledException or TimeoutException or ObjectDisposedException){if(ex is AuthenticationException)Console.Error.WriteLine("TLS rejected.");}
            finally{Capacity.Release();}
        }
    }
    static async Task Main(string[] args)
    {
        // Local build only. A fresh certificate and local endpoint are created for this run.
        int port=17894;
        if(args.Length==1){
            using var parent=System.Diagnostics.Process.GetProcessById(int.Parse(args.Single()));
            _=parent.WaitForExitAsync().ContinueWith(_=>Environment.Exit(0));
            await Run(port);
            return;
        }
        await Run(port);
    }
    static async Task Run(int port)
    {
        if(port<1024 || port>65535)throw new ArgumentOutOfRangeException(nameof(port));
        using var rsa=RSA.Create(2048);
        var request=new CertificateRequest("CN=Turismo7Relay",rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
        using var temporary=request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-2),DateTimeOffset.UtcNow.AddDays(1));
        string password=Id();
        using var cert=X509CertificateLoader.LoadPkcs12(temporary.Export(X509ContentType.Pfx,password),password,X509KeyStorageFlags.UserKeySet);
        var listener=new TcpListener(IPAddress.Loopback,port);
        listener.Start(64);
        string pin=Convert.ToBase64String(SHA256.HashData(cert.RawData));
        Console.WriteLine("READY "+pin);
        while(true){
            var tcp=await listener.AcceptTcpClientAsync();
            if(!Capacity.Wait(0)){tcp.Dispose();continue;}
            _=Client(tcp,cert);
        }
    }
}
