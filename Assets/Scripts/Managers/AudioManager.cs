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

        GameObject persistentRoot = transform.root.gameObject;
        DontDestroyOnLoad(persistentRoot);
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
        musicSource.volume = newVolume * (_musicDucked ? 0.4f : 1f);
    }

    private bool _musicDucked;

    /// <summary>Ducks music while an alarm is active (called by AlarmFeedback).</summary>
    public void SetMusicDuck(bool ducked)
    {
        if (_musicDucked == ducked) return;
        _musicDucked = ducked;
        if (musicSource != null)
            musicSource.volume = musicSource.volume * (ducked ? 0.4f : 2.5f);
        // Note: changeMusicVolume applies the same factor, keeping levels consistent.
    }


    public float getMusicVolume()
    {
        return musicSource.volume;
    }

    public float getSFXVolume()
    {
        return sfxSource.volume;
    }

}
