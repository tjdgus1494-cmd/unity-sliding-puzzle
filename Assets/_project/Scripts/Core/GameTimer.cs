using System;
using UnityEngine;

namespace TilePuzzle
{
    public sealed class GameTimer : MonoBehaviour
    {
        public event Action<float> ElapsedTimeChanged;

        public float ElapsedTime { get; private set; }
        public bool IsRunning { get; private set; }
        private int lastNotifiedSecond = -1;

        private void Update()
        {
            if (!IsRunning)
            {
                return;
            }

            ElapsedTime += Time.deltaTime;
            NotifyIfSecondChanged();
        }

        public void ResetTimer()
        {
            ElapsedTime = 0f;
            IsRunning = false;
            lastNotifiedSecond = -1;
            NotifyIfSecondChanged();
        }

        public void StartTimer()
        {
            IsRunning = true;
        }

        public void Pause()
        {
            IsRunning = false;
        }

        public void Resume()
        {
            IsRunning = true;
        }

        public void Stop()
        {
            IsRunning = false;
        }

        private void NotifyIfSecondChanged()
        {
            int currentSecond = Mathf.Max(0, Mathf.FloorToInt(ElapsedTime));
            if (currentSecond == lastNotifiedSecond)
            {
                return;
            }

            lastNotifiedSecond = currentSecond;
            ElapsedTimeChanged?.Invoke(ElapsedTime);
        }
    }
}
