using System;
using System.Collections.Generic;
using System.Text;
using Core.Utility;
using Core.ZLog;
using UnityEngine;
namespace Audio
{
    public sealed class AudioResourceManager:IAudioResourceProvider
    {
        [SerializeField]private string _loadPath="AudioPacks";

        private Dictionary<string,AudioResourcePack> _packs=new();
        private Dictionary<string,AudioClip> _clips=new();
        
        
        public AudioResourceManager()
        {
            LoadAudioResData();
        }
        public AudioClip RequestClip(in string name)
        {  
            if(_clips.TryGetValue(name,out var clip))
            {
                return clip;
            }
            ZLog.LogError<AudioResourceManager>("找不到此clip, name = "+name);
            return null;
        }

        
        private void LoadAudioResData()
        {
            var packs=Resources.LoadAll<AudioResourcePack>($"{_loadPath}");
            StringBuilder sb=new("已加载的Clip:\n");
            foreach(var pack in packs)
            {
                _packs.Add(pack.name,pack);
                foreach(var clip in pack.Clips)
                {
                    _clips.Add($"{pack.name}.{clip.name}",clip);
                    sb.AppendLine($"{pack.name}.{clip.name}");
                }
            }
            ZLog.Log<AudioResourceManager>($"已加载 {_packs.Count} 个音频包, {_clips.Count} 个Clip",frequency:LogFrequency.Low);
            ZLog.Log<AudioResourceManager>(sb.ToString(),frequency:LogFrequency.Low);
        }

    }

}
