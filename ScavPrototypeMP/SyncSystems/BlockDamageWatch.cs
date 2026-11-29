using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace Together;

// log only. stock DamageBlock keeps at most 128 cracks and drops the oldest one when a new one goes past that,
// so a block someone is mining can go back to full health. this says when that happens and what made the new cracks.
[HarmonyPatch(typeof(WorldGeneration), nameof(WorldGeneration.DamageBlock), new Type[] { typeof(Vector2Int), typeof(float), typeof(bool), typeof(bool), typeof(bool) })]
static class WorldGeneration_DamageBlock_WatchPatch {
    // the cap in stock DamageBlock
    const int StockCap = 128;
    // a dropped crack is logged when it was at least this far along
    const float LogDroppedFraction = 0.1f;
    const float DropLogPeriod = 5f;
    const float SummaryPeriod = 60f;
    // a summary is only worth a line once the list is close to the cap
    const int SummaryMinCount = 100;

    static float _dropLoggedAt = -1000f;
    static float _windowStart = -1f;
    static int _new;
    static int _dropped;
    static readonly Dictionary<string, int> _newBy = new();

    static void Prefix(WorldGeneration __instance, Vector2Int pos) {
        if (!Net.IsRunning)
            return;
        try {
            List<BlockDamage> list = __instance.blockDamages;
            int n = list.Count;
            for (int i = 0; i < n; i++) {
                if (list[i].pos == pos) {
                    Summary(n);
                    return;
                }
            }
            // a new crack. the stack is only read near the cap, where it matters
            _new++;
            string caller = n >= SummaryMinCount ? Caller() : "(while under " + SummaryMinCount + ")";
            _newBy.TryGetValue(caller, out int c);
            _newBy[caller] = c + 1;
            if (n >= StockCap) {
                _dropped++;
                NoteDropped(__instance, list[0], n, caller);
            }
            Summary(n + 1);
        } catch (Exception e) {
            log.warn("BLOCKDMG watch: " + e.Message, false);
        }
    }

    static void NoteDropped(WorldGeneration world, BlockDamage d, int count, string caller) {
        BlockInfo info = world.GetBlockInfo(world.GetBlock(d.pos));
        if (info == null || info.health <= 0f || d.damage < info.health * LogDroppedFraction)
            return;
        float now = Time.unscaledTime;
        if (now - _dropLoggedAt < DropLogPeriod)
            return;
        _dropLoggedAt = now;
        log.l($"BLOCKDMG {count} cracked cells, a new one from {caller} drops the one at {d.pos} ({info.name} {d.damage:0}/{info.health:0}), it goes back to full health", false);
    }

    static void Summary(int count) {
        float now = Time.unscaledTime;
        if (_windowStart < 0f) {
            _windowStart = now;
            return;
        }
        if (now - _windowStart < SummaryPeriod)
            return;
        if (_new > 0 && (count >= SummaryMinCount || _dropped > 0)) {
            var sb = new StringBuilder();
            foreach (KeyValuePair<string, int> kv in _newBy) {
                if (sb.Length > 0)
                    sb.Append(", ");
                sb.Append(kv.Key).Append('=').Append(kv.Value);
            }
            log.l($"BLOCKDMG last {now - _windowStart:0}s ({(Net.IsServer ? "host" : "client")}): {count} cracked cells, {_new} new, {_dropped} dropped by the cap. new from: {sb}", false);
        }
        _windowStart = now;
        _new = 0;
        _dropped = 0;
        _newBy.Clear();
    }

    // the first frame above both DamageBlock overloads and the patch wrappers. an exact name match, so a
    // caller like ClientReceiver__PlayerDamageBlockRelay is named rather than skipped
    static string Caller() {
        StackFrame[] frames = new StackTrace(2, false).GetFrames();
        if (frames == null)
            return "?";
        for (int i = 0; i < frames.Length; i++) {
            var m = frames[i].GetMethod();
            if (m == null)
                continue;
            string name = m.Name;
            if (name == "DamageBlock" || name.StartsWith("DMD"))
                continue;
            return (m.DeclaringType != null ? m.DeclaringType.Name + "." : "") + name;
        }
        return "?";
    }
}
