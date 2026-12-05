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
        public AudioClip RequestClip(ref string name)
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
            foreach(var pack in packs)
            {
                _packs.Add(pack.name,pack);
                foreach(var clip in pack.Clips)
                {
                    _clips.Add(clip.name,clip);
                }
            }
            ZLog.Log($"已加载 {_packs.Count} 个音频包, {_clips.Count} 个Clip");
        }

    }

}
