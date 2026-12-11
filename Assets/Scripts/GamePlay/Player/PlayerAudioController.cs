using System.Collections.Generic;
using Audio;
using Core.Utility;
using GamePlay.HoldSystem;
using GamePlay.Player.Simulation;
using UnityEngine;

namespace GamePlay.Player
{
    /// <summary>将玩家武器动作转换为本地或远端的音效播放。</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioPlayer), typeof(PlayerBrain), typeof(PlayerWeaponController))]
    [RequireComponent(typeof(PlayerHolder))]
    public sealed class PlayerAudioController : MonoBehaviour
    {
        private static readonly string[] FireClipKeys =
        {
            "AK47.ak47_01", "AK47.ak47_02", "AK47.ak47_03", "AK47.ak47_04"
        };

        private readonly List<AudioClip> _fireClips = new(FireClipKeys.Length);
        private AudioClip _ak47EquipClip;
        private AudioClip _reloadStartClip;
        private AudioClip _reloadEndClip;
        private AudioClip _knifeDrawClip;
        private AudioClip _knifeDraw2Clip;
        private int _lastFireIndex = -1;

        private AudioPlayer _audioPlayer;
        private PlayerBrain _brain;
        private PlayerHolder _holder;
        private PlayerWeaponController _weapon;

        private void Awake()
        {
            _audioPlayer = GetComponent<AudioPlayer>();
            _brain = GetComponent<PlayerBrain>();
            _holder = GetComponent<PlayerHolder>();
            _weapon = GetComponent<PlayerWeaponController>();
            LoadClips(GameModule.AudioResourceManager);
        }

        private void OnEnable()
        {
            _weapon.OnShot += OnShot;
            _weapon.OnReload += OnReload;
            _weapon.OnReloadEnd += OnReloadEnd;
            _weapon.OnKnifeStateChanged += OnKnifeStateChanged;
            _holder.OnWeaponChanged += OnWeaponChanged;
        }

        private void OnDisable()
        {
            _holder.OnWeaponChanged -= OnWeaponChanged;
            _weapon.OnKnifeStateChanged -= OnKnifeStateChanged;
            _weapon.OnReloadEnd -= OnReloadEnd;
            _weapon.OnReload -= OnReload;
            _weapon.OnShot -= OnShot;
        }

        private void LoadClips(IAudioResourceProvider resources)
        {
            _fireClips.Clear();
            _lastFireIndex = -1;
            foreach (string key in FireClipKeys)
            {
                AudioClip clip = FindClip(resources, key);
                if (clip != null)
                    _fireClips.Add(clip);
            }

            _ak47EquipClip = FindClip(resources, "AK47.ak47_boltpull_01");
            _reloadStartClip = FindClip(resources, "AK47.ak47_clipout_01");
            _reloadEndClip = FindClip(resources, "AK47.ak47_addammo_02");
            _knifeDrawClip = FindClip(resources, "ButterflyKnife.bknife_draw01");
            _knifeDraw2Clip = FindClip(resources, "ButterflyKnife.bknife_draw02");
        }

        private static AudioClip FindClip(IAudioResourceProvider resources, string key) =>
            resources != null && resources.TryRequestClip(key, out AudioClip clip) ? clip : null;

        private void OnShot(Gun gun)
        {
            if (!TryGetSpatialization(gun, out bool spatialize))
                return;

            AudioClip clip = SelectFireClip();
            if (clip != null)
                _audioPlayer.PlayOneShot(AudioChannelType.Weapon.FIRE, clip, spatialize);
        }

        private AudioClip SelectFireClip()
        {
            int count = _fireClips.Count;
            if (count == 0)
                return null;

            int index = Random.Range(0, count);
            if (count > 1 && index == _lastFireIndex)
                index = (index + Random.Range(1, count)) % count;

            _lastFireIndex = index;
            return _fireClips[index];
        }

        private void OnWeaponChanged()
        {
            if (_brain.Role == PawnRole.Predicted && _holder.CurrentWeapon is AK47 && _ak47EquipClip != null)
                _audioPlayer.PlayOneShot(AudioChannelType.Weapon.RELOAD, _ak47EquipClip, spatialize: false);
        }

        private void OnKnifeStateChanged(Knife knife, KnifeState state)
        {
            if (state != KnifeState.Preparing || _brain.Role != PawnRole.Predicted ||
                _holder.CurrentController is not KnifeController controller || !ReferenceEquals(controller.Knife, knife))
                return;

            bool usesSecondDraw = _brain.Motion?.StateMachine.View == EPlayerModelType.FP && controller.UsesSecondDraw;
            AudioClip clip = SelectKnifeDrawClip(usesSecondDraw);
            if (clip != null)
                _audioPlayer.PlayOneShot(AudioChannelType.Weapon.RELOAD, clip, spatialize: false);
        }

        private AudioClip SelectKnifeDrawClip(bool usesSecondDraw) => usesSecondDraw ? _knifeDraw2Clip : _knifeDrawClip;

        private void OnReload(Gun gun) => PlayReloadClip(gun, _reloadStartClip);

        private void OnReloadEnd(Gun gun) => PlayReloadClip(gun, _reloadEndClip);

        private void PlayReloadClip(Gun gun, AudioClip clip)
        {
            if (clip != null && TryGetSpatialization(gun, out bool spatialize))
                _audioPlayer.PlayOneShot(AudioChannelType.Weapon.RELOAD, clip, spatialize);
        }

        private bool TryGetSpatialization(Gun gun, out bool spatialize)
        {
            PawnRole role = _brain.Role;
            spatialize = role == PawnRole.Interpolated;
            return gun is AK47 && (role == PawnRole.Predicted || spatialize);
        }
    }
}
