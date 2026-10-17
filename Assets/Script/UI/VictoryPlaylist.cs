using System;
using System.Collections.Generic;
using UnityEngine;

namespace Outbreak.UI
{
    /// <summary>
    /// Danh sách nhạc thắng; WinScreenUI chọn ngẫu nhiên 1 bài mỗi trận.
    /// Mỗi bài chỉnh được điểm bắt đầu (vào thẳng khúc hay) và âm lượng riêng.
    /// Asset mặc định: Assets/Resources/UI/WinScreen/InfectedVictoryPlaylist.asset
    /// </summary>
    [CreateAssetMenu(menuName = "Outbreak/Win Screen/Victory Playlist", fileName = "VictoryPlaylist")]
    public class VictoryPlaylist : ScriptableObject
    {
        [Serializable]
        public class Track
        {
            public AudioClip clip;
            [Tooltip("Bắt đầu phát từ giây thứ mấy của bài (vào thẳng khúc hay).")]
            [Min(0f)] public float startAtSeconds;
            [Tooltip("Âm lượng riêng của bài, nhân với Infected Victory Volume của WinScreenUI.")]
            [Range(0f, 1.5f)] public float volume = 1f;
        }

        public List<Track> tracks = new List<Track>();
    }
}
