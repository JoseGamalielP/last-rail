using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// State is committed between scenes, never while an expedition is in progress.
// Retrying a station therefore restores the exact arrival checkpoint.
public static class LastRailCampaign
{
    public const string MenuScene = "MenuPrincipal";
    public const string TrainScene = "TrenFenix";
#if UNITY_EDITOR
    private static readonly string SaveKey = Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(),"-lr34QA")>=0 ? "LAST_RAIL_V34_QA" : "LAST_RAIL_REMASTERED_CAMPAIGN_1";
#else
    private const string SaveKey = "LAST_RAIL_REMASTERED_CAMPAIGN_1";
#endif
    public static readonly string[] Scenes = { "EstacionDelMercado", "CamposDeTrigo", "BarrioDeHardware", "EstacionCentral", "EstacionGenesis" };
    public static readonly string[] Titles = { "Estación del Mercado", "Campos de Trigo", "Barrio de Hardware", "Estación Central", "Estación Génesis" };

    [Serializable] private sealed class Checkpoint
    {
        public int version = 1;
        public int station = 1;
        public bool aboard;
        public float health = 100;
        public float fuel = 68;
        public int parts;
        public int provisions;
        public int medical;
        public int integrity = 100;
        public int reputation;
        public int passengers = 1;
        public int allegiance;
        public int ending;
        public V65ArsenalSnapshot arsenal;
        public string[] rewards;
    }

    private static Checkpoint data;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() { data = null; PendingArrival = -1; }
    private static Checkpoint Data => data ??= new Checkpoint();
    public static int Station => Data.station;
    public static float Health => Data.health;
    public static float Fuel => Data.fuel;
    public static int Parts => Data.parts;
    public static int Provisions => Data.provisions;
    public static int Medical => Data.medical;
    public static int Integrity => Data.integrity;
    public static int Reputation => Data.reputation;
    public static int Passengers => Data.passengers;
    public static int Allegiance => Data.allegiance;
    public static int Ending => Data.ending;
    public static bool HasSave => PlayerPrefs.HasKey(SaveKey);
    public static V65ArsenalSnapshot Arsenal => Data.arsenal;
    public static bool IsExpeditionScene(string s) => Array.IndexOf(Scenes,s)>=0;
    public static bool HasReward(string id) => !string.IsNullOrWhiteSpace(id) && Data.rewards!=null && Array.IndexOf(Data.rewards,id)>=0;
    public static bool ClaimReward(string id)
    {
        if(string.IsNullOrWhiteSpace(id)||HasReward(id))return false;
        var old=Data.rewards ?? Array.Empty<string>();
        Data.rewards=new string[old.Length+1];Array.Copy(old,Data.rewards,old.Length);Data.rewards[old.Length]=id;
        // Only the id is made durable now; health/ammo checkpoint and retry semantics remain separate.
        if(HasSave) Save();
        return true;
    }

    public static void EnsureStation(int station)
    {
        if (data == null || Data.station != station || Data.aboard || Data.ending != 0)
            data = new Checkpoint { station = station };
    }

    public static void EnsureTrain()
    {
        if (data == null || !Data.aboard) data = new Checkpoint { station = 2, aboard = true, parts = 1, medical = 1, provisions = 1 };
    }

    public static void NewGame()
    {
        data = new Checkpoint();
        Save();
        SceneManager.LoadScene("IntroduccionCinematica");
    }

    public static bool ContinueGame()
    {
        if (!HasSave) return false;
        try
        {
            var value = JsonUtility.FromJson<Checkpoint>(PlayerPrefs.GetString(SaveKey));
            if (value == null || value.version != 1 || value.station < 1 || value.station > 5 || value.ending != 0) return false;
            value.health = Mathf.Clamp(value.health, 1, 100);
            value.fuel = Mathf.Clamp(value.fuel, 0, 100);
            value.integrity = Mathf.Clamp(value.integrity, 0, 100);
            value.parts = Mathf.Max(0, value.parts);
            value.medical = Mathf.Max(0, value.medical);
            value.provisions = Mathf.Max(0, value.provisions);
            data = value;
            SceneManager.LoadScene(Data.aboard ? TrainScene : Scenes[Station - 1]);
            return true;
        }
        catch (Exception e) { Debug.LogWarning("LAST RAIL: guardado no válido: " + e.Message); return false; }
    }

    private static void Save()
    {
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(Data));
        PlayerPrefs.Save();
    }

    public static void Depart(int next, float health, float fuel, int parts, int provisions, int medical, int reputation, int allegiance = 0)
    {
        if (next < 2 || next > 5 || Data.aboard) return;
        var weapon=LastRailScene.Find<LastRailV6.Combat.ExpeditionRangedAttack>(SceneManager.GetActiveScene());
        if(weapon)
        {
            var snapshot=weapon.Capture();var stock=new LastRailV6.Combat.ExpeditionInventoryState(60);
            if(stock.TryRestore(snapshot.items))
            {
                stock.TryAdd("ammo",8);
                if(next>=3)stock.TryAdd("shell",4);
                snapshot.items=stock.Capture();
            }
            Data.arsenal=snapshot;
        }
        Data.station = next;
        Data.aboard = true;
        Data.health = Mathf.Clamp(health, 1f, 100f);
        Data.fuel = Mathf.Clamp(fuel, 0f, 100f);
        Data.parts = Mathf.Max(0, parts);
        Data.provisions = Mathf.Max(0, Data.provisions + provisions);
        Data.medical = Mathf.Max(0, Data.medical + medical);
        Data.reputation += reputation;
        if (next == 4) Data.passengers++;
        if (allegiance != 0) Data.allegiance = allegiance;
        Save();
        SceneManager.LoadScene(TrainScene);
    }

    public static bool Heal()
    {
        if (!Data.aboard || Data.medical <= 0 || Data.health >= 100f) return false;
        Data.medical--; Data.health = Mathf.Min(100f, Data.health + 35); Save(); return true;
    }
    public static bool Eat()
    {
        if (!Data.aboard || Data.provisions <= 0 || Data.health >= 100f) return false;
        Data.provisions--; Data.health = Mathf.Min(100f, Data.health + 15); Save(); return true;
    }
    public static bool Repair()
    {
        if (!Data.aboard || Data.parts <= 0 || Data.integrity >= 100) return false;
        Data.parts--; Data.integrity = Mathf.Min(100, Data.integrity + 30); Save(); return true;
    }
    public static bool EmergencyFuel()
    {
        if (!Data.aboard || Data.fuel >= 12 || Data.integrity <= 10) return false;
        Data.integrity -= 10; Data.fuel = Mathf.Min(100, Data.fuel + 20); Save(); return true;
    }
    // A recovery option avoids an unrecoverable checkpoint if both resources are exhausted.
    public static bool RequestAid()
    {
        if (!Data.aboard || (Data.integrity > 10 && Data.fuel >= 12)) return false;
        Data.integrity = Mathf.Max(25, Data.integrity);
        Data.fuel = Mathf.Max(12, Data.fuel);
        Data.reputation--;
        Save(); return true;
    }
    public static bool CommitJourney(bool accelerate)
    {
        int cost = accelerate ? 18 : 12;
        if (!Data.aboard || Data.fuel < cost || Data.integrity <= 0) return false;
        Data.fuel -= cost;
        Data.integrity = Mathf.Max(0, Data.integrity - (accelerate ? 8 : 3));
        Data.aboard = false;
        Save();
        return true;
    }
    public static int PendingArrival { get; private set; } = -1;
    public static void ShowArrival(int index)
    {
        PendingArrival = index;
        SceneManager.LoadScene("IntroduccionCinematica");
    }
    public static int ConsumeArrival()
    {
        int index = PendingArrival;
        PendingArrival = -1;
        return index;
    }
    public static void Arrive() { ShowArrival(Station - 1); }
    public static void ToMenu() { SceneManager.LoadScene(MenuScene); }
    public static int Finish(int choice, int reputationDelta)
    {
        Data.reputation += reputationDelta;
        Data.ending = choice == 3 ? 3 : choice == 1 && Data.reputation >= (Data.allegiance == 3 ? 4 : 2) ? 1 : 2;
        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();
        return Data.ending;
    }
}
