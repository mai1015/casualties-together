#if FULLGAME
using CasualtiesTogetherUtils;
using LiteNetLib;
using LiteNetLib.Utils;
using UnityEngine;

namespace Together;

// Stock ElderThornbackBehaviour.OnDestroy gives the forest boss reward (defeat music, mood, TOPOFTHEFOODCHAIN)
// from the copy's own health at that moment. A client's copy only has the health the host last sent, and the
// host deletes the boss in the frame it dies, before any packet with the dead health goes out. So a client
// always saw the boss alive and never got the reward. The host now sends where the boss died, and each
// client in range runs the stock reward for its own body.
public static class ThornbackDefeatSync {
    const string MessageName = "together.thornbackdefeated";

    public struct Pin {
        public bool set;
        public CoUtils prevOverride;
        public Body prevSpeaker;
    }

    // the unlock gate trusts the current override body or speaker, and those can still name another
    // player's body here. this reward is always the local player's own.
    public static Pin PinLocal() {
        Pin pin = new Pin {
            set = true,
            prevOverride = CoUtils_instance_MultiplayerPatch.cur_override_instance,
            prevSpeaker = SpeechCharContext.speaker,
        };
        CoUtils_instance_MultiplayerPatch.cur_override_instance = null;
        SpeechCharContext.speaker = null;
        return pin;
    }

    public static void Unpin(Pin pin) {
        if (!pin.set) {
            return;
        }
        CoUtils_instance_MultiplayerPatch.cur_override_instance = pin.prevOverride;
        SpeechCharContext.speaker = pin.prevSpeaker;
    }

    internal static void Server_Announce(Vector2 pos) {
        if (!Net.IsRunning || !Net.IsServer) {
            return;
        }
        NetDataWriter writer = Multiplayer.CreateNamedWriter(MessageName);
        writer.Put(pos.x);
        writer.Put(pos.y);
        Net.Server_SendToClients(DeliveryMethod.ReliableOrdered, writer, clientIds: ServerMain.AllClientIdsExceptHost);
        // WRITER END;
    }

    // client copy is going away (death, unload or scene change). its health is stale, so only the
    // part of stock OnDestroy that doesn't depend on it runs here.
    internal static bool Client_OnDestroy() {
        Body body = PlayerCamera.main != null ? PlayerCamera.main.body : null;
        if (body != null) {
            body.horrifiedLevel = 0f;
        }
        return false;
    }

    [CTPostInit]
    static void Register() {
        Multiplayer.RegisterCustomClientReceiver(MessageName, (reader) => {
            reader.Get(out float x);
            reader.Get(out float y);
            RewardLocal(new Vector2(x, y));
        });
    }

    //OG: ElderThornbackBehaviour.OnDestroy V7.0.1, the health <= 0 branch
    static void RewardLocal(Vector2 bossPos) {
        Body body = PlayerCamera.main != null ? PlayerCamera.main.body : null;
        if (body == null || Vector2.Distance(bossPos, body.transform.position) >= ElderThornbackBehaviour.maxDistance) {
            return;
        }
        body.horrifiedLevel = 0f;
        body.happiness += 40f;
        body.caffeinated += 600f;
        if (MusicManager.main != null) {
            MusicManager.main.StopDrone(15);
        }
        Sound.Play("music/thornbackDefeat", Vector2.zero, true, false, null, 1f, 1f, true, true);
        if (MusicManager.main != null) {
            MusicManager.main.StopSong();
        }
        PlayerCamera.main.threatMusicTime = 0f;

        Pin pin = PinLocal();
        try {
            SteamManager.TryUnlockAchievement("TOPOFTHEFOODCHAIN", false);
        } finally {
            Unpin(pin);
        }
    }
}
#endif
