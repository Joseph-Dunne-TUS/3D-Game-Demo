using UnityEngine;
using UnityEngine.Audio;

[CreateAssetMenu(menuName = "Border Isolation/Audio Library")]
public sealed class AudioLibrary : ScriptableObject
{
    [Header("Mixer outputs")]
    [SerializeField] internal AudioMixerGroup music;
    [SerializeField] internal AudioMixerGroup ambience;
    [SerializeField] internal AudioMixerGroup characters;
    [SerializeField] internal AudioMixerGroup gameplay;
    [SerializeField] internal AudioMixerGroup ui;

    [Header("Characters")]
    [SerializeField] internal AudioClip footsteps;
    [SerializeField] internal AudioClip zombieGroan;
    [SerializeField] internal AudioClip zombieAttack;
    [SerializeField] internal AudioClip zombieDetection;
    [SerializeField] internal AudioClip survivorBreathing;
    [SerializeField] internal AudioClip hurt;
    [SerializeField] internal AudioClip heal;
    [SerializeField] internal AudioClip lowHealth;
    [SerializeField] internal AudioClip death;

    [Header("Interactions")]
    [SerializeField] internal AudioClip equip;
    [SerializeField] internal AudioClip holster;
    [SerializeField] internal AudioClip scan;
    [SerializeField] internal AudioClip examine;
    [SerializeField] internal AudioClip admit;
    [SerializeField] internal AudioClip reject;
    [SerializeField] internal AudioClip breach;
    [SerializeField] internal AudioClip terminalClick;
    [SerializeField] internal AudioClip terminalPurchase;
    [SerializeField] internal AudioClip terminalError;
    [SerializeField] internal AudioClip supplies;

    [Header("Atmosphere and narrative")]
    [SerializeField] internal AudioClip street;
    [SerializeField] internal AudioClip campWind;
    [SerializeField] internal AudioClip generator;
    [SerializeField] internal AudioClip sirens;
    [SerializeField] internal AudioClip radio;
    [SerializeField] internal AudioClip radioStatic;
    [SerializeField] internal AudioClip shiftComplete;
    [SerializeField] internal AudioClip nextDay;
    [SerializeField] internal AudioClip research;
    [SerializeField] internal AudioClip victory;
    [SerializeField] internal AudioClip defeat;

    [Header("Menu and music")]
    [SerializeField] internal AudioClip click;
    [SerializeField] internal AudioClip hover;
    [SerializeField] internal AudioClip menuMusic;
    [SerializeField] internal AudioClip campaignMusic;
    [SerializeField] internal AudioClip victoryMusic;
    [SerializeField] internal AudioClip defeatMusic;
}
