using HarmonyLib;
using System;
using UnityEngine;

namespace Together {
    // CrystalEnemy stuck and timeBeforeAttack for the SyncInfo write and apply.
    // Traverse looked both fields up by name for every crystal, every host frame.
    // a missing field falls back to Traverse, so a game update cannot break the class.
    internal static class CrystalWire {
        static bool _tried;
        static AccessTools.FieldRef<CrystalEnemy, bool> _stuck;
        static AccessTools.FieldRef<CrystalEnemy, float> _timer;

        static void Bind() {
            if (_tried) {
                return;
            }
            _tried = true;
            try {
                _stuck = AccessTools.FieldRefAccess<CrystalEnemy, bool>("stuck");
                _timer = AccessTools.FieldRefAccess<CrystalEnemy, float>("timeBeforeAttack");
            } catch (Exception e) {
                _stuck = null;
                _timer = null;
                Plugin.log.LogWarning("[crystalwire] field refs unavailable, using Traverse: " + e.Message);
            }
        }

        internal static bool Stuck(CrystalEnemy enemy) {
            Bind();
            if (_stuck != null) {
                return _stuck(enemy);
            }
            return Traverse.Create(enemy).Field("stuck").GetValue<bool>();
        }

        internal static float Timer(CrystalEnemy enemy) {
            Bind();
            if (_timer != null) {
                return _timer(enemy);
            }
            return Traverse.Create(enemy).Field("timeBeforeAttack").GetValue<float>();
        }

        internal static void Set(CrystalEnemy enemy, bool stuck, float timer) {
            Bind();
            if (_stuck != null && _timer != null) {
                _stuck(enemy) = stuck;
                _timer(enemy) = timer;
                return;
            }
            Traverse manifest = Traverse.Create(enemy);
            manifest.Field("stuck").SetValue(stuck);
            manifest.Field("timeBeforeAttack").SetValue(timer);
        }

        // clients only read the timer below 0 (hum pitch, windup streak). 0 and up all look the same.
        // the countdown above 0 goes out in quarter seconds, rounded up, so it is never sent as 0 early
        // and a handed-off host is at most 0.25s late. the windup itself stays exact.
        internal static float WireTimer(float timer) {
            if (timer > 0f) {
                return Mathf.Ceil(timer * 4f) * 0.25f;
            }
            return timer;
        }
    }
}
