using System;

namespace Ecos.Gameplay
{
    /// <summary>
    /// Temporizadores sem corrotina (o dono chama Tick). Ideia do Unity-Improved-Timers
    /// (adammyhre, MIT): contagem regressiva, cronômetro e intervalo, com eventos de início/fim.
    /// </summary>
    public abstract class GameTimer
    {
        public float Time { get; protected set; }
        public bool Running { get; protected set; }
        public event Action Started, Stopped;

        public void Start() { Running = true; OnStart(); Started?.Invoke(); }
        public void Stop() { if (!Running) return; Running = false; Stopped?.Invoke(); }
        public void Pause() => Running = false;
        public void Resume() => Running = true;
        protected virtual void OnStart() { }
        public abstract void Tick(float dt);
    }

    /// <summary>Contagem regressiva (bomba, prazo de fuga, janela de QTE).</summary>
    public class CountdownTimer : GameTimer
    {
        public float Duration { get; }
        public CountdownTimer(float seconds) { Duration = Math.Max(0f, seconds); Time = Duration; }
        public float Progress => Duration <= 0f ? 1f : 1f - Time / Duration;
        public bool Finished => Time <= 0f;
        protected override void OnStart() => Time = Duration;

        public override void Tick(float dt)
        {
            if (!Running) return;
            Time -= dt;
            if (Time <= 0f) { Time = 0f; Stop(); }
        }
    }

    /// <summary>Cronômetro (tempo do capítulo, recorde).</summary>
    public class StopwatchTimer : GameTimer
    {
        protected override void OnStart() => Time = 0f;
        public override void Tick(float dt) { if (Running) Time += dt; }
    }

    /// <summary>Dispara a cada intervalo (sirene, giro da câmera de segurança).</summary>
    public class IntervalTimer : GameTimer
    {
        public float Interval { get; }
        public event Action Elapsed;
        private float _acc;
        public IntervalTimer(float interval) => Interval = Math.Max(0.001f, interval);
        protected override void OnStart() { _acc = 0f; Time = 0f; }

        public override void Tick(float dt)
        {
            if (!Running) return;
            Time += dt;
            _acc += dt;
            while (_acc >= Interval) { _acc -= Interval; Elapsed?.Invoke(); }
        }
    }
}
