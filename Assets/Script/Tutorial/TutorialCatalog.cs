using System;
using System.Collections.Generic;
using OUTBREAK.Core;

namespace Outbreak.Tutorial
{
    [Serializable]
    public sealed class TutorialSlide
    {
        public string imageResourceName; // Filename without extension inside Resources/Tutorial/Images/
        public string title;
        public string description;

        public TutorialSlide(string imageResourceName, string title, string description)
        {
            this.imageResourceName = imageResourceName;
            this.title = title;
            this.description = description;
        }
    }

    [Serializable]
    public sealed class TutorialTopic
    {
        public string topicName;
        public List<TutorialSlide> slides;

        public TutorialTopic(string topicName, params TutorialSlide[] slides)
        {
            this.topicName = topicName;
            this.slides = new List<TutorialSlide>(slides);
        }
    }

    /// <summary>
    /// Pure data catalog (SRP) for the Tutorial Book across all 3 roles.
    /// </summary>
    public static class TutorialCatalog
    {
        public static Dictionary<PlayerRole, List<TutorialTopic>> CreateDefault()
        {
            return new Dictionary<PlayerRole, List<TutorialTopic>>
            {
                [PlayerRole.Survivor] = new List<TutorialTopic>
                {
                    new TutorialTopic("Generator Startup",
                        new TutorialSlide("RoleGuide_Survivor_Gen1", "Round 1/3 — Restore Power Grid",
                            "Rotate the circuit tiles to connect power flow from the green [IN] node to the orange [OUT] node."),
                        new TutorialSlide("RoleGuide_Survivor_Gen2", "Round 2/3 — Balance Voltage (220V)",
                            "Toggle circuit breakers (+120V, +70V, +50V, +30V, -20V, +90V) until the current voltage matches the grid target."),
                        new TutorialSlide("RoleGuide_Survivor_Gen3", "Round 3/3 — Sync Frequency",
                            "Adjust Frequency (Hz) and Amplitude (V) sliders until the red waveform aligns with the blue target wave.")
                    ),
                    new TutorialTopic("Transformer #2",
                        new TutorialSlide("RoleGuide_Survivor_Transformer2", "Transformer #2 — Circuit Puzzle",
                            "Install parts from the tray into empty slots (Left Click to rotate, Right Click to retrieve) and reach the target voltage.")
                    ),
                    new TutorialTopic("USB & Decryption",
                        new TutorialSlide("RoleGuide_Survivor_USB", "Find the Research USB",
                            "Search the facility for glowing USB formula fragments needed to unlock the vaccine recipe."),
                        new TutorialSlide("RoleGuide_Survivor_Decrypt", "Keypad Decryption",
                            "Solve the equation displayed on the terminal keypad and press ENTER to unlock the file."),
                        new TutorialSlide("RoleGuide_Survivor_Laptop", "Upload to Research Laptop",
                            "Once you have all required data, bring it to the laptop inside the research lab to access the formula.")
                    ),
                    new TutorialTopic("Vaccine Synthesis (MG4)",
                        new TutorialSlide("RoleGuide_Survivor_Formula", "Solution Guide",
                            "Follow the vial pouring sequence and thermal alignment steps shown in your research guide."),
                        new TutorialSlide("RoleGuide_Survivor_LabBench", "Puzzle 1 — Liquid Measuring",
                            "Insert 3 empty mixing phials onto the Lab Bench and pour between Vial A, B, and C to measure the exact volume."),
                        new TutorialSlide("RoleGuide_Survivor_Picpod2", "Puzzle 2 — Thermal Calibration",
                            "Insert the Semi-Synthesized Vaccine into Picpod2 and press HIGH / MID / LOW until all 3 chambers reach 50°C.")
                    ),
                    new TutorialTopic("Evacuation",
                        new TutorialSlide("RoleGuide_Survivor_EvacQuiz", "Evacuation Quiz",
                            "Answer the tactical medical directives while the helicopter arrives (02:00 timer)."),
                        new TutorialSlide("RoleGuide_Survivor_EvacDefend", "Defend Landing Zone",
                            "Bring the Master Vaccine inside the glowing yellow landing zone! If it is outside, the timer pauses.")
                    ),
                    new TutorialTopic("Controls & Tips",
                        new TutorialSlide("RoleGuide_Controls", "Survivor Controls",
                            "<color=#38BDF8><b>WASD</b></color> Move   <color=#38BDF8><b>Shift</b></color> Sprint   <color=#38BDF8><b>E</b></color> Interact   <color=#38BDF8><b>1–5</b></color> Hotbar\n<color=#38BDF8><b>V</b></color> Talk   <color=#38BDF8><b>H</b></color> Tutorial   <color=#38BDF8><b>Esc</b></color> Close")
                    )
                },
                [PlayerRole.DCA] = new List<TutorialTopic>
                {
                    new TutorialTopic("Map & Doors",
                        new TutorialSlide("RoleGuide_DCA_Doors", "Remote Door Control (45s)",
                            "Open MAP & DOORS on the DCA Tactical Command Dashboard. Hover over any room and click to lock its security doors for 45 seconds.")
                    ),
                    new TutorialTopic("Camera CCTV",
                        new TutorialSlide("RoleGuide_DCA_CCTV", "6 Security Cameras",
                            "Monitor Main Lobby, Resource Storage 1 & 2, Refueling Station, Crafting Area, and Medical Area in real time to call out Infected positions.")
                    ),
                    new TutorialTopic("Evacuation Zone",
                        new TutorialSlide("RoleGuide_DCA_Evac", "Select Evac Zone (5s)",
                            "During the evacuation phase, choose Zone A (Alpha) or Zone B (Beta) within 5 seconds to guide Survivors to extraction.")
                    ),
                    new TutorialTopic("Controls & Tips",
                        new TutorialSlide("RoleGuide_DCA_Tablet", "DCA Tactical Tablet",
                            "<color=#2DD4BF><b>Item:</b></color> DCA Tactical Tablet\n<color=#2DD4BF><b>Key:</b></color> <b>1–5</b> Select slot   <b>LMB</b> Open   <b>Esc</b> Close   <b>V</b> Talk   <b>H</b> Tutorial\n<color=#2DD4BF><b>Function:</b></color> Monitor 6 CCTV cameras, lock doors (45s), and pick Evac Zone A/B.")
                    )
                },
                [PlayerRole.Infected] = new List<TutorialTopic>
                {
                    new TutorialTopic("Sabotage Targets",
                        new TutorialSlide("RoleGuide_Infected_Gen1", "Generator",
                            "Approach the Generator and press E to sabotage it, interrupting Survivor power restoration."),
                        new TutorialSlide("RoleGuide_Infected_Fuel", "Fuel Station",
                            "Disrupt the Refueling Station to slow down facility progress and force Humans to backtrack."),
                        new TutorialSlide("RoleGuide_Infected_Box", "Control Box",
                            "Destroy the wall-mounted electrical/security control box to cut power and create openings."),
                        new TutorialSlide("RoleGuide_Infected_Gen2", "Secondary Generator",
                            "Keep pressure on both power units so Survivors cannot safely complete their minigames.")
                    ),
                    new TutorialTopic("Evolution (Hold T)",
                        new TutorialSlide("RoleGuide_Infected_Evolution", "ADAPTED — Choose First Skill",
                            "Hold <color=#F87171><b>T</b></color> to evolve and pick a skill:\n<color=#FCA5A5><b>Fever</b></color> Spit venom (CD 12s)   <color=#FCA5A5><b>Blight Trail</b></color> 6s trail (CD 22s)   <color=#FCA5A5><b>Paralyze</b></color> Slow strike (CD 16s)")
                    ),
                    new TutorialTopic("Controls & Tips",
                        new TutorialSlide("RoleGuide_Infected", "Infected Instinct",
                            "<color=#F87171><b>WASD</b></color> Move   <color=#F87171><b>Shift</b></color> Sprint   <color=#F87171><b>E</b></color> Sabotage   <color=#F87171><b>LMB</b></color> Attack\n<color=#F87171><b>Hold T</b></color> Evolve   <color=#F87171><b>V</b></color> Talk   <color=#F87171><b>H</b></color> Tutorial   <color=#F87171><b>Esc</b></color> Close")
                    )
                }
            };
        }
    }
}
