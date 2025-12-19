
using System;

using UnityEngine;

using UnityWebSocket;


public class FunASRWebSocketClient
{
    //string url = "ws://127.0.0.1:10095";
    public WebSocket Socket { get; private set; }

    public bool IsConnection { get; private set; }
    public FunASRWebSocketClient(string url)
    {
        Socket = new WebSocket(url);
        Socket.OnClose += OnClose;
        Socket.OnOpen += OnOpen;
        //Socket.OnMessage += OnMessage;
        Socket.OnError += OnError;
    }

    public void Start()
    {
        Debug.Log("Start Connection");
        Socket.ConnectAsync();
    }

    public void Stop()
    {
        Socket.CloseAsync();
        Debug.Log("Stop Connection");
    }

    private void OnOpen(object sender, OpenEventArgs e)
    {
        IsConnection = true;
        WebSocket s = sender as WebSocket;
        Debug.Log($"OnOpen---ServerUrl = {s.Address}");
    }

    private void OnClose(object sender, CloseEventArgs e)
    {

        IsConnection = false;
        Debug.Log("OnClose");
    }

    //private void OnMessage(object sender, MessageEventArgs e)
    //{
    //    Debug.Log("OnMessage--" + e.Data);
    //}

    private void OnError(object sender, ErrorEventArgs e)
    {
        IsConnection = false;
        Debug.Log("OnError--" + e.Message);
    }

    public void Send(string json)
    {
        Socket.SendAsync(json);
    }

    public void Send(byte[] data)
    {
        Socket.SendAsync(data);
    }

    public void SendSpeakEnd()
    {
        //音频数据发送结束后，需要发送结束标志（需要用json序列化）：  //{ "is_speaking": False}
        Socket.SendAsync("{\"is_speaking\": false}");
    }
}
