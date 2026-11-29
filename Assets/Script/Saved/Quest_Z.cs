using System.Collections.Generic;
using UnityEngine;

public class Quest_Z : MonoBehaviour {
    public GameObject weed;
    public GameObject herb;
    public GameObject bone;
    public GameObject relic;
    public GameObject dungeonGate;
    public GameObject boss;
    private Quest Q;
    private bool IsInit;
    private void Awake() {
        Q = BuildChapter1Quest();
    }
    private void OnTriggerEnter2D(Collider2D collision) {
        if (collision.TryGetComponent<IDamageable>(out var player)) {
            if (!player.IsPlayer) return;
        }
        if (IsInit == false) {
            IsInit = true;
            Game_Quest.Instance.StartQuest(Q);
        }
    }
    public Quest BuildChapter1Quest() {
        var quest = new Quest() {
            ID = "CH1_TOWN_CENTER",
            Title = "Chapter 1 - Town Center",
            Stages = new List<Quest_Stage>()
        };
        quest.Stages.Add(new Quest_Stage() {
            StageName = "1. Arrival",
            Mode = ObjectiveMode.Continue,
            Objectives = new List<Quest_Objective> {
                new O_Cutscene() {
                    ID = "CH1_01_CS",
                    Name = "Tiba di Pelabuhan",
                    Desc = "Saksikan kedatanganmu di pelabuhan Town Center",
                    CutsceneID = "CS_CH1_ARRIVAL"
                }
            }
        });
        quest.Stages.Add(new Quest_Stage() {
            StageName = "2. Village",
            Mode = ObjectiveMode.And,
            Objectives = new List<Quest_Objective> {
                new O_Discovery() {
                    ID = "CH1_02",
                    Name = "Temukan Pemukiman",
                    Desc = "Berjalanlah menuju pusat pemukiman warga",
                    NewZoneID = "ZONE_VILLAGE_CENTER"
                },
                new O_Interact() {
                    ID = "CH1_02_Sign",
                    Name = "Baca Papan Petunjuk",
                    Desc = "Periksa 3 papan petunjuk",
                    LimitProgress = 3
                }
            }
        });
        quest.Stages.Add(new Quest_Stage() {
            StageName = "3. Welcome",
            Mode = ObjectiveMode.Continue, 
            Objectives = new List<Quest_Objective> {
                new O_DialogEnd() {
                    ID = "CH1_03_NPC1",
                    Name = "Sapa Penjaga Gerbang",
                    Desc = "Berbicara dengan penjaga",
                    DialogID = "DLG_VILLAGE_GUARD"
                },
                new O_DialogEnd() {
                    ID = "CH1_03_NPC2",
                    Name = "Sapa Kepala Desa Sementara",
                    Desc = "Dengarkan arahan mengenai kondisi Town Center",
                    DialogID = "DLG_VILLAGE_ELDER"
                }
            }
        });
        quest.Stages.Add(new Quest_Stage() {
            StageName = "4. Farm",
            Mode = ObjectiveMode.Continue,
            Spawns = new List<Quest_Spawn> {
                new Quest_Spawn() { prefab = weed }
            },
            Objectives = new List<Quest_Objective>() {
                new O_Eliminate() {
                    ID = "CH1_04_WEEDS",
                    Name = "Bersihkan Ladang",
                    Desc = "Basmi 20 tanaman liar yang mengganggu lahan pertanian.",
                    MobID = "PROP_WILD_WEED",
                    LimitProgress = 20
                },
                new O_SystemAct() {
                    ID = "CH1_04_SAVE",
                    Name = "Checkpoint Ladang",
                    ActionTag = "SAVE_POINT"
                }
            }
        });
        // Save
        quest.Stages.Add(new Quest_Stage() {
            StageName = "5. Guild Inn",
            Mode = ObjectiveMode.Continue,
            Objectives = new List<Quest_Objective>() {
                new O_Discovery() {
                    ID = "CH1_05_ENTER",
                    Name = "Masuk ke Guild Inn",
                    Desc = "Kunjungi penginapan Guild",
                    NewZoneID = "ZONE_GUILD_INN"
                },
                new O_DialogEnd() {
                    ID = "CH_05_INNKEEPTER",
                    Name = "Bicara dengan Pemilik Guild",
                    Desc = "Cari tahu informasi pekerjaan dan keadaan sekitar",
                    DialogID = "DL_GUILD_MASTER"
                }
            }
        });
        // Cutscene 
        quest.Stages.Add(new Quest_Stage() {
            StageName = "6. Terror",
            Mode = ObjectiveMode.Continue,
            Objectives = new List<Quest_Objective> {
                new O_Cutscene() {
                    ID = "CH1_06_CS",
                    Name = "Kabar Buruk",
                    Desc = "Seorang petualang datang ke Guild meminta pertolongan.",
                    CutsceneID = "CS_CH_TERROR"
                }
            }
        });
        return quest;
    }
}
