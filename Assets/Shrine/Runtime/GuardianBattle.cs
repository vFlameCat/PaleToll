using System.Collections.Generic;
using UnityEngine;

namespace Palebell
{
    internal enum GuardianAction { LowerWeapon, Listen, Promise, ReciteOath }

    internal sealed class GuardianBattle
    {
        internal struct Spark
        {
            public Vector2 position;
            public Vector2 velocity;
        }

        public const int MaxHealth = 30;
        public const int MaxTrust = 3;
        private const int OathTrust = 2;
        public const float Width = 352f;
        public const float Height = 182f;
        public const float Radius = 7f;
        public const float SparkRadius = 5f;
        private const float WaveDuration = 4.1f;

        private readonly List<Spark> sparks = new List<Spark>(48);
        private readonly HashSet<GuardianAction> attemptedActions = new HashSet<GuardianAction>();
        private float time;
        private float nextVolley;
        private int volley;
        private int wave;
        private float invulnerability;
        private int runeDamage = 2;
        private bool warded;

        public int Health { get; private set; } = MaxHealth;
        public int Trust { get; private set; }
        public bool CanSpare => Trust == MaxTrust;
        public string Message { get; private set; } = "Страж ждёт, кто первым нарушит тишину.";
        public Vector2 Cursor { get; private set; }
        public IReadOnlyList<Spark> Sparks => sparks;
        public float TimeLeft => Mathf.Max(0, WaveDuration - time);
        public bool Flash => invulnerability > 0 && Mathf.FloorToInt(invulnerability * 16f) % 2 == 0;
        public bool Columns => wave % 2 == 0;

        public bool Warded => warded;

        public void Strike(int damage)
        {
            Health = Mathf.Max(0, Health - damage);
            Message = "Клинок оставляет трещину на каменной броне.";
        }

        public bool HasUsed(GuardianAction action)
        {
            return attemptedActions.Contains(action);
        }

        public bool CanAct(GuardianAction action, bool knowsOath)
        {
            return !CanSpare && !HasUsed(action) && (action != GuardianAction.ReciteOath || knowsOath);
        }

        public bool TryAct(GuardianAction action, bool knowsOath)
        {
            if (!CanAct(action, knowsOath))
                return false;

            attemptedActions.Add(action);
            Trust = Mathf.Min(MaxTrust, Trust + (action == GuardianAction.ReciteOath ? OathTrust : 1));
            Message = CanSpare
                ? "Страж отступает и убирает руны. Его можно пощадить."
                : action switch
                {
                    GuardianAction.LowerWeapon => "Ты опускаешь клинок. Страж отвечает более слабыми рунами.",
                    GuardianAction.Listen => "«Я боюсь, что звон разбудит туман». Страж замечает, что ты слушаешь.",
                    GuardianAction.Promise => "«Я только зажгу колокол». Страж вслушивается в обещание.",
                    _ => "«Я здесь, чтобы звонить, а не властвовать». Страж узнаёт клятву."
                };
            return true;
        }

        public void BeginWave(string message = null, bool softened = false, bool ward = false)
        {
            if (message != null)
                Message = message;
            wave++;
            time = 0;
            nextVolley = 0.6f;
            volley = 0;
            invulnerability = 0;
            runeDamage = softened ? 1 : 2;
            warded = ward;
            Cursor = Vector2.zero;
            sparks.Clear();
        }

        public bool Step(float delta, Vector2 motion, ShrineRun run)
        {
            time += delta;
            invulnerability = Mathf.Max(0, invulnerability - delta);
            var position = Cursor + motion * (157f * delta);
            Cursor = new Vector2(
                Mathf.Clamp(position.x, -Width / 2f + Radius, Width / 2f - Radius),
                Mathf.Clamp(position.y, -Height / 2f + Radius, Height / 2f - Radius));

            if (time >= nextVolley && time < WaveDuration - 0.5f)
            {
                SpawnVolley();
                nextVolley += 0.62f;
            }

            var collision = (Radius + SparkRadius) * (Radius + SparkRadius);
            for (var index = sparks.Count - 1; index >= 0; index--)
            {
                var spark = sparks[index];
                spark.position += spark.velocity * delta;
                if (Mathf.Abs(spark.position.x) > Width / 2f + 14f ||
                    Mathf.Abs(spark.position.y) > Height / 2f + 14f)
                {
                    sparks.RemoveAt(index);
                    continue;
                }

                if (invulnerability <= 0 && (spark.position - Cursor).sqrMagnitude <= collision)
                {
                    if (warded)
                    {
                        warded = false;
                        Message = "Оберег погасил руну.";
                    }
                    else
                    {
                        run.TakeDamage(runeDamage);
                        invulnerability = run.Invulnerability;
                    }
                    sparks.RemoveAt(index);
                    continue;
                }
                sparks[index] = spark;
            }

            return time >= WaveDuration;
        }

        private void SpawnVolley()
        {
            if (Columns)
            {
                var gap = 1 + volley * 2 % 6;
                for (var lane = 0; lane < 8; lane++)
                    if (lane != gap && lane != gap + 1)
                        sparks.Add(new Spark {
                            position = new Vector2(-147 + lane * 42, -Height / 2f - 6),
                            velocity = new Vector2(0, 115)
                        });
            }
            else
            {
                var direction = volley % 2 == 0 ? 1f : -1f;
                var gap = volley * 2 % 5;
                for (var lane = 0; lane < 6; lane++)
                    if (lane != gap && lane != gap + 1)
                        sparks.Add(new Spark {
                            position = new Vector2(-direction * (Width / 2f + 6), -73 + lane * 29),
                            velocity = new Vector2(direction * 151, 0)
                        });
            }
            volley++;
        }
    }
}
