using UnityEngine;

namespace CeyoRush
{
    // Yapay zeka surucu: yaris cizgisi takibi, viraj hizi, sollama, kacinma, saldiri ve savunma.
    public class AIDriver
    {
        readonly Car car;
        readonly Personality pers;
        public float skill;
        float mulNow = 1f;
        float laneOffset;
        float avoidOffset;
        float dodgeOffset, dodgeTimer;
        float thinkTimer;
        float driftTimer;
        float reverseTimer;
        float aggression;
        float lineBias;

        public AIDriver(Car c, Personality p, float skill)
        {
            car = c; pers = p; this.skill = skill;
            laneOffset = Random.Range(-5f, 5f);
            thinkTimer = Random.Range(0.5f, 1.5f);
            aggression = p == Personality.Agresif ? 1f : (p == Personality.Dengeli ? 0.55f : 0.2f);
            lineBias = Random.Range(0.6f, 1f);
        }

        public void Drive(float dt, bool raceActive)
        {
            var tr = Game.I.track;
            var player = Game.I.player;
            if (!raceActive) { car.throttle = 0; car.steer = 0; car.handbrake = false; return; }
            if (car.finished)
            {
                // bitisten sonra sakin tur
                FollowLine(dt, 0.55f);
                return;
            }

            // lastik bandi (rubber band): oyuncuya gore beceri ayari
            float mul = 1f;
            if (player != null && !player.finished)
            {
                float diff = player.progress - car.progress; // + ise oyuncu onde
                mul = 1f + Mathf.Clamp(diff / 450f, -0.07f, 0.08f);   // oyuncuyla orantili: geride kalan yetisir, onde olan biraz yavaslar
            }
            float sk = skill * mul;
            mulNow = mul;

            // kacinma: onumuzdeki arac
            float desiredAvoid = 0f;
            Vector3 fwd = car.Forward;
            foreach (var o in Game.I.cars)
            {
                if (o == car || o.wrecked) continue;
                Vector3 d = o.pos - car.pos;
                float along = Vector3.Dot(d, fwd);
                if (along < 0 || along > 22f) continue;
                float side = Vector3.Dot(d, car.Right);
                if (Mathf.Abs(side) > 3.2f) continue;
                float closing = car.ForwardSpeed - Vector3.Dot(o.vel, fwd);
                if (closing < 1f && along > 8f) continue;
                // agresifler oyuncuya carpmayi tercih eder
                if (o.isPlayer && pers == Personality.Agresif && Random.value < 0.004f) continue;
                float myLat = tr.Lateral(car.pos, car.idx);
                float dirSide = side > 0 ? -1f : 1f;
                if (Mathf.Abs(myLat + dirSide * 5f) > Track.HalfWidth - 2f) dirSide = -dirSide;
                desiredAvoid = dirSide * (4.5f - Mathf.Abs(side)) * 1.3f;
                break;
            }
            // mayin / elektrik alani kacinma
            var mine = Game.I.combat.MineAhead(car, 40f);
            if (mine != null)
            {
                float side = Vector3.Dot(mine.pos - car.pos, car.Right);
                desiredAvoid += (side > 0 ? -1f : 1f) * 4f * (0.5f + skill * 0.5f);
            }
            var zone = Game.I.combat.ZoneAhead(car, 45f);
            if (zone != null)
            {
                float side = Vector3.Dot(zone.pos - car.pos, car.Right);
                desiredAvoid += (side > 0 ? -1f : 1f) * 6f;
            }
            // agresif: yakindaki oyuncuya yanasma
            if (player != null && pers == Personality.Agresif && !player.wrecked)
            {
                Vector3 d = player.pos - car.pos;
                if (d.magnitude < 9f && Mathf.Abs(Vector3.Dot(d, fwd)) < 4f)
                    desiredAvoid += Mathf.Sign(Vector3.Dot(d, car.Right)) * 3f;
            }
            avoidOffset = Mathf.Lerp(avoidOffset, desiredAvoid, 1f - Mathf.Exp(-3f * dt));

            // fuzeden kacma (kalkan yoksa zikzak)
            if (Game.I.combat.MissileIncoming(car, 60f) && !car.ShieldActive)
            {
                dodgeTimer -= dt;
                if (dodgeTimer <= 0) { dodgeTimer = Random.Range(0.4f, 0.8f); dodgeOffset = Random.Range(-1f, 1f) * 7f * skill; }
            }
            else dodgeOffset = Mathf.Lerp(dodgeOffset, 0, dt);

            FollowLine(dt, sk);

            // takilma kontrolu
            if (car.HasControl && car.Speed < 3f && car.throttle > 0) car.stuckTimer += dt; else car.stuckTimer = Mathf.Max(0, car.stuckTimer - dt);
            if (car.stuckTimer > 1.5f) { reverseTimer = 1.1f; car.stuckTimer = 0; }
            if (reverseTimer > 0)
            {
                reverseTimer -= dt;
                car.throttle = -1f;
                car.steer = -car.steer;
            }

            Think(dt);
        }

        void FollowLine(float dt, float sk)
        {
            var tr = Game.I.track;
            float speed = Mathf.Max(car.Speed, 10f);
            int look = Mathf.RoundToInt((9f + speed * 0.45f) / Track.Spacing);
            int ti = tr.Wrap(car.idx + look);
            // yaris cizgisi: virajlarda ice yanas
            float curvAhead = tr.SignedCurvAhead(car.idx, look / 2, look + 20);
            float racing = Mathf.Clamp(curvAhead * 380f, -1f, 1f) * 7.5f * lineBias;
            float lat = Mathf.Clamp(laneOffset * 0.6f + racing + avoidOffset + dodgeOffset, -Track.HalfWidth + 2.2f, Track.HalfWidth - 2.2f);
            Vector3 target = tr.P[ti] + tr.R[ti] * lat;
            Vector3 to = target - car.pos; to.y = 0;
            float ang = Vector3.SignedAngle(car.Forward, to, Vector3.up);
            car.steer = Mathf.Clamp(ang / 22f, -1f, 1f);

            // viraj hizi
            int brakeLook = Mathf.RoundToInt((18f + speed * 1.55f) / Track.Spacing);
            float maxCurv = tr.MaxCurvAhead(car.idx, 2, brakeLook);
            float latAcc = car.GripAcc * 0.95f * Mathf.Clamp(sk, 0.75f, 1f);
            float vTarget = maxCurv > 1e-4f ? Mathf.Sqrt(latAcc / maxCurv) : 999f;
            vTarget = Mathf.Min(vTarget, car.model.maxSpeed * (car.nitroTimer > 0 ? 1.25f : 1f) * Mathf.Lerp(0.94f, 1.0f, Mathf.Clamp01(sk)) * Mathf.Clamp(mulNow, 0.95f, 1.03f));
            float vf = car.ForwardSpeed;
            if (vf < vTarget - 1f) car.throttle = 1f;
            else if (vf > vTarget + 4f) car.throttle = -1f;
            else if (vf > vTarget + 1.5f) car.throttle = 0f;
            else car.throttle = 0.6f;
            car.throttle *= Mathf.Clamp01(sk * 1.05f);
            if (car.throttle < 0.3f && vf < vTarget - 1f) car.throttle = 0.3f;

            // gosterisli drift (agresif + keskin viraj)
            driftTimer -= dt;
            car.handbrake = false;
            if (pers != Personality.Savunmaci && Mathf.Abs(tr.Curv[tr.Wrap(car.idx + 6)]) > 0.018f && vf > 28f && driftTimer <= 0 && Random.value < 0.02f)
                driftTimer = 0.35f;
            // (rakipler el freniyle savrulmaz: temiz surus)
        }

        float giftTimer = 6f;

        void Think(float dt)
        {
            thinkTimer -= dt;
            if (thinkTimer > 0) return;
            thinkTimer = Random.Range(0.3f, 0.7f) / Mathf.Lerp(0.8f, 1.3f, aggression);
            if (!car.HasControl) return;
            // rakipler de guc topluyor: yolda ugramasalar da belli araliklarla bir guc kazanirlar (gerideki daha sik)
            giftTimer -= thinkTimer;
            if (giftTimer <= 0 && car.items.Count < 2 && !Game.I.cfg.hardcore)
            {
                giftTimer = Random.Range(7f, 11f) * (car.place > 3 ? 0.7f : 1f);
                var pt = PowerInfo.Random();
                if (pt != PowerType.Nitro || car.place > 1) car.GiveItem(pt);
            }
            if (car.items.Count == 0) return;
            var cb = Game.I.combat;
            var tr = Game.I.track;
            Car player = Game.I.player;

            // savunma
            bool incoming = cb.MissileIncoming(car, 70f);
            var near = cb.NearestIncoming(car);
            if (incoming)
            {
                if (near != null && (near.pos - car.pos).magnitude < 20f && car.UseType(PowerType.Wave, false)) return;
                if (car.UseType(PowerType.Shield, false)) return;
                // arkaya fuze ya da mayin: gelen fuzeyi havada patlatir
                if (near != null && (near.pos - car.pos).magnitude < 45f)
                {
                    if (car.UseType(PowerType.Mine, true)) return;
                    if (car.UseType(PowerType.Missile, true)) return;
                }
            }
            if (car.Health01 < 0.45f && car.UseType(PowerType.Repair, false)) return;
            if (pers == Personality.Savunmaci && car.Health01 < 0.7f && car.UseType(PowerType.Repair, false)) return;

            Car prefer = pers == Personality.Agresif ? player : null;
            Car ahead = cb.PickAhead(car, prefer);
            Car behind = cb.FindBehind(car, 50f);
            float aheadDist = ahead != null ? Vector3.Distance(ahead.pos, car.pos) : 999f;

            // saldiri
            if (ahead != null && Random.value < 0.55f + aggression * 0.45f)
            {
                if (car.UseType(PowerType.Missile, false)) return;
                if (aheadDist < 70f && Vector3.Angle(car.Forward, ahead.pos - car.pos) < 10f && car.UseType(PowerType.Bolt, false)) return;
                if (aheadDist < 90f && car.UseType(PowerType.Shock, false)) return;
                if (aheadDist > 20f && aheadDist < 42f && pers == Personality.Agresif && car.UseType(PowerType.Mine, false)) return;
            }
            // yakin cevre: dalga
            int close = 0;
            foreach (var o in Game.I.cars) if (o != car && !o.wrecked && (o.pos - car.pos).sqrMagnitude < 13f * 13f) close++;
            if ((close >= 2 || (close >= 1 && aggression > 0.8f)) && car.UseType(PowerType.Wave, false)) return;

            // arkadaki takipciye
            if (behind != null)
            {
                if (car.UseType(PowerType.Mine, true)) return;
                if (aggression > 0.5f && Random.value < 0.4f && car.UseType(PowerType.Missile, true)) return;
                if (pers == Personality.Savunmaci && car.UseType(PowerType.Shield, false)) return;
                if (Random.value < 0.3f && car.UseType(PowerType.Bolt, true)) return;
            }
            // simsek
            if (car.place > 1 && Random.value < 0.5f && car.UseType(PowerType.Shock, false)) return;
            if (car.place == 1 && behind != null && car.UseType(PowerType.Shock, true)) return;

            // nitro: duzlukte
            float curv = tr.MaxCurvAhead(car.idx, 0, 50);
            if (curv < 0.006f && car.Speed > 20f && car.UseType(PowerType.Nitro, false)) return;

            // envanter dolu ise bir seyler kullan
            if (car.items.Count >= 3 && Random.value < 0.3f)
            {
                var t = car.items[0];
                if (t == PowerType.Shield || t == PowerType.Repair || t == PowerType.Nitro || PowerInfo.Offensive(t))
                    car.UseType(t, t == PowerType.Mine);
            }
        }
    }
}
