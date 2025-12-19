using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Serialization;

using Newtonsoft.Json;

using Unity.VisualScripting;

using UnityEngine;

using UnityWebSocket;

public static class FunASRMode
{
    public const string online_2pass_rsp = "2pass-online";
    public static string offline_2pass_rsp = "2pass-offline";

    public const string offline_req = "offine";
    public const string online_req = "online";

}

public class FunASR_Voice2Text_Online : MonoBehaviour
{
    private bool _isRecording;

    string _recBuff;
    string _onlineBuff;

    public int _sampleRate = 16000;
    public int _chunkDurationMs = 100;
    public int _channel = 1;
    public int _chunkSize;

    string _micDevice;
    private string _url = "ws://127.0.0.1:10096/";
    FunASRWebSocketClient _client;

    AudioClip _clip;
    public AudioSource _audioSource;

    FunASRConfigRequest ConfigReq = new FunASRConfigRequest();



    void Start()
    {
        _micDevice = Microphone.devices[0];

        _chunkSize = _sampleRate * 2 * _chunkDurationMs / 1000;
        Debug.Log("_chunkSize = " + _chunkSize);

        ConfigReq.mode = FunASRMode.online_req;

        _client = new FunASRWebSocketClient(_url);
        _client.Socket.OnMessage += OnReceiveMessage;
        _client.Start();
    }

    private void OnReceiveMessage(object sender, MessageEventArgs e)
    {
        var rsp = JsonConvert.DeserializeObject<FunASRResponse>(e.Data);
        if (rsp.mode == FunASRMode.online_2pass_rsp)
        {
            _onlineBuff += rsp.text;
            Debug.LogWarning(_recBuff + _onlineBuff);
        }
        else if (rsp.mode == FunASRMode.offline_2pass_rsp)
        {
            _recBuff += rsp.text;
            _onlineBuff = string.Empty;
            Debug.LogWarning(_recBuff);
        }

        if (rsp.is_final)
        {
            _recBuff = string.Empty;
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Q))
        {
            if (Microphone.IsRecording(_micDevice))
            {
                _isRecording = false;
                _client.SendSpeakEnd();
                Microphone.End(_micDevice);
            }
            else
            {
                _isRecording = true;
                _client.Send(JsonConvert.SerializeObject(ConfigReq));
                _clip = Microphone.Start(_micDevice, true, _chunkDurationMs / 1000 + 1, 16000);
                SendAudioData();
            }

        }

        if (Input.GetKeyDown(KeyCode.E))
        {
            _audioSource.clip = _clip;
            _audioSource.Play();
        }
    }

    public async void SendAudioData()
    {
        try
        {
            while (_isRecording && _client != null && _client.IsConnection)
            {
                byte[] pcmBytes = CaptureAudioToPCM();
                if (pcmBytes != null && pcmBytes.Length > 0)
                {
                    // 严格按顺序发送，单次只发一个块，间隔匹配音频时长
                    _client.Send(pcmBytes);
                }

                await Task.Delay(_chunkDurationMs);
            }
        }
        catch (Exception e) { Debug.LogError(e.Message + e.StackTrace); }
    }


    private byte[] CaptureAudioToPCM()
    {
        if (!Microphone.IsRecording(_micDevice) || _clip == null)
        {
            Debug.LogWarning("麦克风未录制！");
            return null;
        }

        // 关键：获取麦克风当前录制位置，只读取最新的音频数据（避免读旧数据）
        int recordPos = Microphone.GetPosition(_micDevice);
        int sampleCount = Mathf.Min(_chunkSize / 2, _clip.samples - recordPos); // 16bit=2字节/采样
        if (sampleCount <= 0) return null;

        // 只读取最新的sampleCount个采样（而非全量）
        float[] samples = new float[sampleCount * _clip.channels];
        _clip.GetData(samples, recordPos /*- sampleCount*/); // 从最新位置读取

        // 转为16bit PCM字节流（保持顺序）
        byte[] pcmBytes = new byte[samples.Length * 2];
        for (int i = 0; i < samples.Length; i++)
        {
            float sample = Mathf.Clamp(samples[i], -1f, 1f);
            short pcm = (short)(sample * short.MaxValue);
            byte[] temp = BitConverter.GetBytes(pcm);
            pcmBytes[i * 2] = temp[0];
            pcmBytes[i * 2 + 1] = temp[1];
        }

        return pcmBytes;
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
