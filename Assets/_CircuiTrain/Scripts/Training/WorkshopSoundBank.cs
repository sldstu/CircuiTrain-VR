using UnityEngine;
using UnityEngine.Audio;

namespace CircuiTrain.Training
{
    public enum WorkshopCue { Select, Lock, ScrewTurn, Grip, Strip, Seat, Clip, Meter, Done, MissionStart, MissionEnd, Cancel, Error, Switch }

    [CreateAssetMenu(menuName="CircuiTrain/Workshop sound bank")]
    public sealed class WorkshopSoundBank : ScriptableObject
    {
        public AudioClip[] clips;
        public AudioMixerGroup effectsBus;
        [Range(0,1)] public float volume=.8f;
    }
}
