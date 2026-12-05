# OUTBREAK

> **Asymmetric Multiplayer Survival Puzzle & Containment Game**

[![Unity](https://img.shields.io/badge/Unity-6000.3.22f1-000000?logo=unity)](https://unity.com/)
[![Photon Fusion](https://img.shields.io/badge/Photon-Fusion%202-004480)](https://www.photonengine.com/fusion)
[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![React](https://img.shields.io/badge/React-19-61DAFB?logo=react&logoColor=black)](https://react.dev/)
[![Firebase](https://img.shields.io/badge/Firebase-Auth%20%26%20Firestore-FFCA28?logo=firebase&logoColor=black)](https://firebase.google.com/)

---

## Overview

**OUTBREAK** is an asymmetric multiplayer survival horror and tactical puzzle game set inside a quarantined biological research facility. Players are divided into two opposing factions with contrasting objectives:

- **Humans**
  - **Survivors:** Solve environmental puzzles (minigames), restore auxiliary power, decontaminate biohazard zones, collect fragmented research formulas, synthesize the master vaccine, and execute an emergency evacuation.
  - **DCA Operator (Disease Control Agency):** Provides tactical off-field support using the DCA Tactical Tablet (monitoring CCTV cameras, remotely controlling doors, and tracking the facility layout).
- **Infected:** Spread viral strains, sabotage human progress, and incapacitate opposing players before they can synthesize the vaccine and evacuate.

---

## Key Features

- **Real-Time Multiplayer (Photon Fusion 2):** Create or join sessions via unique Room Codes, synchronized ready states, procedural role assignment, networked movement/animations, and scene transitions managed under `StateAuthority`.
- **Integrated Voice Chat (Unity Vivox):** Real-time in-game voice communication.
- **Modular Inventory & Item System (SRP):** 5-slot hotbar built on an extensible `IItemBehavior` architecture (flashlight, DCA tablet, bio-radar scanner, keycards, medical supplies, and crafting materials).
- **Objectives & Environmental Minigames:** Power restoration, decryption, decontamination, and vaccine synthesis paired with Infected sabotage mechanics.
- **Backend API & Admin Web Portal:** Account authentication and match/player data management powered by ASP.NET Core 8 + Firebase Firestore, paired with a React Admin dashboard.

---

## Architecture & Tech Stack

| Component | Directory | Core Technologies |
| --- | --- | --- |
| **Game Client** | `Assets/`, `Packages/`, `ProjectSettings/` | Unity 6 (`6000.3.22f1`), C#, Photon Fusion 2, Unity Vivox, Input System, NavMesh, Sentry |
| **Backend API** | `Outbreak.Api/` | ASP.NET Core 8.0, Firebase Admin SDK, Google Cloud Firestore, JWT Auth, Swagger |
| **Unit Tests** | `Outbreak.Api.Tests/` | .NET 8 Test Suite |
| **Admin Portal** | `Outbreak.AdminWeb/` | React 19, Vite 8, Tailwind CSS 3, Recharts, Axios, Firebase JS SDK |
| **Documentation** | `Docs/` | GDD, SRS, SDD, ERD (`OUTBREAK_ERD_Mermaid.md`), Test Summary |

---

## Repository Structure

```text
OUTBREAK_CAPSTONES_V1/
├── Assets/                     # Unity C# scripts, scenes, prefabs, models, and UI
├── Packages/                   # Unity package manifest (manifest.json)
├── ProjectSettings/            # Unity project configuration
├── Outbreak.Api/               # ASP.NET Core 8 Web API backend
├── Outbreak.Api.Tests/         # Unit tests for the backend API
├── Outbreak.AdminWeb/          # Admin Web portal (React + Vite + Tailwind)
├── Docs/                       # Project documentation (GDD, SRS, SDD, Testcases)
├── Dockerfile                  # Docker configuration for Outbreak.Api
├── OUTBREAK_ERD_Mermaid.md     # Entity Relationship Diagram (ERD)
└── TEST_SUMMARY.md             # Test execution summary
```

---

## Getting Started

### 1. Game Client (Unity)

**Prerequisites:** Unity Editor **6000.3.22f1** (Unity 6).

1. Clone the repository:
   ```bash
   git clone https://github.com/HunterNoOne/OUTBREAK_CAPSTONES_V1.git
   ```
2. Open **Unity Hub** -> **Add** -> select the `OUTBREAK_CAPSTONES_V1` folder.
3. Open the project with Unity `6000.3.22f1` and wait for packages to import.
4. Configure your Photon App ID and Firebase settings (if required), then open the startup scene and press **Play**.

### 2. Backend API (`Outbreak.Api`)

**Prerequisites:** [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) and a `firebase-service-account.json` credential file.

1. Navigate to the API directory and create your environment file:
   ```bash
   cd Outbreak.Api
   cp .env.example .env
   ```
2. Place `firebase-service-account.json` inside `Outbreak.Api/` and fill in the environment variables in `.env`.
3. Run the API:
   ```bash
   dotnet restore
   dotnet run
   ```
4. Run unit tests:
   ```bash
   dotnet test Outbreak.Api.Tests
   ```
5. Or run with **Docker** (from the repository root):
   ```bash
   docker build -t outbreak-api .
   docker run -p 10000:10000 outbreak-api
   ```

### 3. Admin Web (`Outbreak.AdminWeb`)

**Prerequisites:** [Node.js](https://nodejs.org/) (v18+ recommended).

1. Navigate to the Admin Web directory and configure environment variables:
   ```bash
   cd Outbreak.AdminWeb
   cp .env.example .env.local
   ```
2. Install dependencies and start the development server:
   ```bash
   npm install
   npm run dev
   ```
3. Build for production:
   ```bash
   npm run build
   ```

---

## Project Documentation

- [Game Design Document (GDD)](Docs/OUTBREAK_GDD_bao_cao_v1.md)
- [Software Requirement Specification (SRS)](Docs/SRS_OUTBREAK_SU26SE_EN.md)
- [Software Design Document (SDD)](Docs/Report4_Software%20Design%20Document.docx.md)
- [Entity Relationship Diagram (ERD)](OUTBREAK_ERD_Mermaid.md)
- [Test Summary](TEST_SUMMARY.md)

---

## Development Team

Software Engineering Capstone Project – FPT University.

- **Supervisor:** Dao Quoc Tuan
- **Team Members:**
  - **Le Duc Trieu** – Team Leader
  - **Nguyen Tien Dat** – Member
  - **Nguyen Dinh Phuc** – Member
  - **Nguyen Anh Khoa** – Member
