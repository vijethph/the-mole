using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Audio;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [SerializeField] AudioSource musicSource;
    [SerializeField] AudioSource sfxSource;

    [SerializeField] List<Sound> SfxSounds;
    [SerializeField] List<Sound> MusicSounds;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Persist ONLY the audio manager (music continuity). Marking the whole
        // Managers root DontDestroyOnLoad left a stale PlayerManager/Mole alive
        // across scene loads, which broke character switching after floor restarts.
        // MusicSource/SFXSource are authored as siblings under the Managers root,
        // so bring them along before that root dies with the scene.
        if (musicSource != null) musicSource.transform.SetParent(transform, false);
        if (sfxSource != null) sfxSource.transform.SetParent(transform, false);
        transform.SetParent(null); // DontDestroyOnLoad requires a root object
        DontDestroyOnLoad(gameObject);
    }


    public void playSFX(String name)
    {
        Sound sound = SfxSounds.Find(x => x.name == name);

        if (sound == null)
        {
            Debug.LogWarning($"No sound with name: {name}");
            return;
        }

        sfxSource.clip = sound.clip;
        sfxSource.Play();
    }
    public void playMusic(String name)
    {
        Sound sound = MusicSounds.Find(x => x.name == name);

        if (sound == null)
        {
            Debug.LogWarning($"No music with name: {name}");
            return;
        }

        musicSource.clip = sound.clip;
        musicSource.Play();
    }

    public void changeSFXVolume(float newVolume)
    {
        sfxSource.volume = newVolume;
    }

    public void changeMusicVolume(float newVolume)
    {
        _baseMusicVolume = newVolume;
        if (musicSource != null)
            musicSource.volume = newVolume * (_musicDucked ? 0.4f : 1f);
    }

    private bool _musicDucked;
    private float _baseMusicVolume = 1f;

    /// <summary>Ducks music while an alarm is active (called by AlarmFeedback).</summary>
    public void SetMusicDuck(bool ducked)
    {
        if (_musicDucked == ducked) return;
        _musicDucked = ducked;
        if (musicSource != null)
            musicSource.volume = _baseMusicVolume * (ducked ? 0.4f : 1f);
    }


    public float getMusicVolume()
    {
        return _baseMusicVolume;
    }

    public float getSFXVolume()
    {
        return sfxSource.volume;
    }

}
