using UnityEngine;
using System.Collections;
using System.IO;
using System;
using System.Net.Http;
using Newtonsoft.Json;
using System.Threading.Tasks;
using UnityEditor.PackageManager;
using UnityWebSocket;


public class FunASR_Voice2Text_Offline : MonoBehaviour
{
    private string _micDevice;
    private int _sampleRate = 16000; // 必须匹配FunASR的16kHz
    private int _channels = 1; // 单声道
    private int _recordLength = 5; // 每次录制时间（秒）
    private bool _isLoop = false;

    FunASRConfigRequest ConfigReq = new FunASRConfigRequest();


    public AudioSource _audioSource;
    AudioClip _clip;

    FunASRWebSocketClient _client;

    string _url = "ws://127.0.0.1:10095/";

    void Start()
    {
        // 获取默认麦克风设备
        _micDevice = Microphone.devices[0];

        ConfigReq.mode = FunASRMode.offline_req;

        _client = new FunASRWebSocketClient(_url);
        _client.Socket.OnMessage += OnReceiveMessage;
        _client.Start();
    }

    private void OnReceiveMessage(object sender, MessageEventArgs e)
    {
        Debug.Log("OnMessage--" + e.Data);
    }

    private async void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            var IsRecording = !Microphone.IsRecording(_micDevice);
            if (IsRecording)
            {
                _clip = Microphone.Start(_micDevice, _isLoop, _recordLength, _sampleRate);
            }
            else
            {
                Microphone.End(_micDevice);
            }
            _audioSource.clip = _clip;
        }
        if (Input.GetKeyDown(KeyCode.Q))
        {
            SendAudioFileData();
        }
        if (Input.GetKeyDown(KeyCode.W))
        {
            _audioSource.Play();
        }
    }

    public void SendAudioFileData()
    {
        _client.Send(JsonConvert.SerializeObject(ConfigReq));
        var data = AudioClipUtils.ConvertClipToBytes(_clip);
        _client.Send(data);
        SendEndReq();
    }

    /// <summary>
    ///  发送请求告诉服务端音频发送完毕
    /// </summary>
    public async void SendEndReq()
    {
        //await Task.Delay(10);
        await Task.Delay(10);
        _client.SendSpeakEnd();
    }


    private void OnApplicationQuit()
    {
        if (_client != null)
        {
            _client.Stop();
            _client = null;
        }
    }
}