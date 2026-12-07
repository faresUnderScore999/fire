# Suivi 3 - Rapport final (Jasser Yahyaoui)

## RAPPORT FINAL

### Resume par etape

| Etape | Description | Resultat |
|-------|-------------|----------|
| 1 | Exploration (aucune modif) | Dependances identifiees, pas de modeles de mains 3D dans le projet |
| 2 | Suppression dependances desktop | PlayerControlLock, XRInteractableBridge crees ; EmergencyPhone, DecisionPanel, FireManager, ExitZone modifies |
| 3 | Grab & spray VR | VRExtinguisherSpray + ExtinguisherSafetyPin crees |
| 4 | Locomotion & sockets | SocketEventReporter cree ; config locomotion dans la checklist |
| 5 | Mains | ControllerHandAnimator cree ; pas de modele 3D de main dans le projet (a importer) |
| 6 | UI en VR | WristHUD cree ; conversion canvas dans la checklist |
| 7 | Nettoyage | Dossiers « 2 » dupliques identifies pour suppression |

### Decisions prises

1. **PlayerControlLock** : detection VR par presence de XROrigin. En VR, desactive tous les LocomotionProvider sous le rig. En desktop, delegue a PlayerMove.ControlsEnabled + curseur. Utilise la reflexion sur le nom de type (`LocomotionProvider`) pour eviter un import dur du namespace exact (a verifier si le namespace `UnityEngine.XR.Interaction.Toolkit.Locomotion` compile correctement).
2. **XRInteractableBridge** : utilise `selectEntered` (grip) pour declencher Interactable.Interact(). Choix : grip plutot que trigger car c'est l'action "Select" standard XRI.
3. **VRExtinguisherSpray** : spray sur `nozzle.forward` (visee physique, pas de camera). Haptiques via `InputDevices.GetDeviceAtXRNode()` (API Unity XR stable, independante de XRI).
4. **ExtinguisherSafetyPin** : desactivation du GameObject au retrait (XRI lache automatiquement l'objet desactive). Option `disablePin` pour sauter la goupille.
5. **ControllerHandAnimator** : utilise InputActionReference (Select Value) + lissage exponentiel 0.08s, compatible avec n'importe quel Animator ayant un float "Grip".
6. **WristHUD** : accroche au poignet gauche avec lissage, offset configurable.
7. **ExitZone** : detecte le joueur VR via `XROrigin` en plus de `PlayerMove`.

### Fichiers non modifies (propriete incertaine)

Aucun fichier hors de mes dossiers n'a ete modifie.

### APIs a verifier dans Unity

| Script | API | Risque |
|--------|-----|--------|
| PlayerControlLock | Reflexion sur `LocomotionProvider` base type name | Devrait fonctionner si le nom de classe n'a pas change en XRI 3.7 |
| VRExtinguisherSpray | `XRBaseInteractor.handedness` / `InteractorHandedness` | Introduit en XRI 3.0, devrait exister en 3.7 |
| VRExtinguisherSpray | `InputDevices.GetDeviceAtXRNode().SendHapticImpulse()` | API Unity XR Core stable |
| XRInteractableBridge | `XRSimpleInteractable` dans `Interactables` namespace | Standard XRI 3.x |
| SocketEventReporter | `XRSocketInteractor` dans `Interactors` namespace | Standard XRI 3.x |

### Nettoyage (assets supprimes)

*A completer apres verification GUID — voir section dediee en bas.*

### Liste des commits

1. `Suivi3 - step 2: PlayerControlLock, XRInteractableBridge, modifications VR des scripts existants`
2. `Suivi3 - step 3: VRExtinguisherSpray et ExtinguisherSafetyPin`
3. `Suivi3 - step 4: SocketEventReporter`
4. `Suivi3 - step 5: ControllerHandAnimator`
5. `Suivi3 - step 6: WristHUD`
6. `Suivi3 - step 7: cleanup unused assets` *(si applicable)*
7. `Suivi3 - rapport et checklist`

---

## CHECKLIST INSPECTOR / SCENE (dans l'ordre)

### Prealable : ouvrir JasserScene_VR

Toutes les operations ci-dessous se font dans **JasserScene_VR**.

---

### Etape 2 — PlayerControlLock + XRInteractableBridge

#### 2.1 PlayerControlLock
1. Selectionner le **XR Origin (XR Rig)** dans la hierarchie.
2. **Add Component** > `PlayerControlLock`.
3. Laisser `Force Desktop Mode` decoche.

#### 2.2 XRInteractableBridge sur l'alarme
1. Selectionner l'objet **AlarmStation** (celui qui a le composant `Interactable`).
2. **Add Component** > `XR Simple Interactable` (namespace XRI).
3. **Add Component** > `XR Interactable Bridge`.
4. Sur le XR Simple Interactable : verifier que le Collider de l'alarme est assigne comme collider d'interaction (ou ajouter un Box/Sphere Collider si absent, cocher `isTrigger`).

#### 2.3 XRInteractableBridge sur le telephone
1. Selectionner l'objet **EmergencyPhone** (celui qui a le composant `Interactable`).
2. **Add Component** > `XR Simple Interactable`.
3. **Add Component** > `XR Interactable Bridge`.
4. Meme verification de collider.

---

### Etape 3 — Grab & spray (extincteur VR)

#### 3.1 Extincteur principal
1. Selectionner l'objet extincteur dans la scene VR (ou creer un prefab).
2. **Add Component** > `Rigidbody` :
   - Mass : **2** kg
   - Interpolate : **Interpolate**
   - Collision Detection : Continuous
   - Use Gravity : true
3. **Add Component** > `XR Grab Interactable` :
   - Movement Type : **Velocity Tracking**
   - Use Dynamic Attach : **Off** (decoche)
   - Throw On Detach : true
4. Creer un **enfant vide** nomme **GripPose** sur la poignee de l'extincteur.
   - Positionner/orienter pour que la main virtuelle tienne naturellement la poignee.
   - Dans XR Grab Interactable > **Attach Transform** : glisser **GripPose**.
5. **Add Component** > `VR Extinguisher Spray` :
   - Water Prefab : glisser le prefab **WaterBall** (`Assets/prefab/Jasser/WaterBall.prefab`)
   - Nozzle : creer un enfant vide **Nozzle** au bout du tuyau, oriente vers l'avant (Z+). Glisser ici.
   - Spray Vfx : (optionnel) particule de brume sur le nozzle
   - Safety Pin : glisser le composant ExtinguisherSafetyPin (voir 3.2)
6. **Physics Layer** : mettre l'extincteur sur le layer **Default** (pas Ignore Raycast).
7. **Physics Layer Matrix** (Edit > Project Settings > Physics) : decocher la collision **Water x Ignore Raycast** pour que les projectiles ne touchent pas le rig XR.

#### 3.2 Goupille de securite
1. Creer un enfant de l'extincteur nomme **SafetyPin**.
2. Ajouter un mesh (anneau/cylindre) representant la goupille.
3. **Add Component** > `Rigidbody` (Is Kinematic : true).
4. **Add Component** > `XR Grab Interactable` :
   - Movement Type : **Instantaneous**
5. **Add Component** > `Extinguisher Safety Pin` :
   - Disable Pin : decoche (activer la goupille).
6. Sur le `VR Extinguisher Spray` de l'extincteur parent : glisser **SafetyPin** dans le champ Safety Pin.

#### 3.3 Verification
- Lancer la scene avec le XR Interaction Simulator.
- Grab l'extincteur (grip) : il suit la main.
- Trigger sans pin retire : pas de spray.
- Grab la goupille avec l'autre main : elle disparait.
- Trigger : spray actif, haptiques ressenties, projectiles visibles.

---

### Etape 4 — Locomotion et sockets

#### 4.1 Locomotion (sur le XR Origin)

Le XR Origin avec Starter Assets devrait deja avoir les composants suivants. Verifier/ajuster :

| Composant | Champ | Valeur |
|-----------|-------|--------|
| **Locomotion Mediator** | (present sous XR Origin) | - |
| **XR Body Transformer** | (present) | - |
| **Dynamic Move Provider** (Starter Assets) | Move Speed | **1** m/s |
| | Head Relative (left hand) | **Head Relative** |
| **Snap Turn Provider** | Turn Amount | **45** deg |
| | (right stick) | Verifier l'action assignee |
| **Gravity Provider** | Gravity Layer Mask | Inclure le layer du **sol** |
| **Tunneling Vignette** | (Add Component si absent) | Parametre par defaut |

#### 4.2 Teleportation
1. Selectionner le **sol** (Floor/Ground).
2. **Add Component** > `Teleportation Area`.
3. Creer des **Teleportation Anchor** aux positions cles :
   - Pres de l'alarme
   - Pres du telephone
   - Pres de la sortie (ExitZone)
4. Pour chaque anchor : positionner le Transform, orienter la direction de sortie.

#### 4.3 Socket extincteur (mur)
1. Creer un objet vide **ExtinguisherSocket** au mur ou doit etre accroche l'extincteur.
2. **Add Component** > `XR Socket Interactor` :
   - Interaction Layer Mask : creer un layer XRI **Extincteur** (dans XRI Interaction Layers, pas les physics layers).
   - Show Interactable Hover Meshes : true (optionnel)
3. Ajouter un **Sphere Collider** (is Trigger : true, radius ~0.3).
4. Creer un enfant **AttachPose** positionne/oriente pour que l'extincteur rentre bien dans le support.
   - Socket > Attach Transform : glisser AttachPose.
5. Sur l'**extincteur** (XR Grab Interactable) : ajouter le layer XRI **Extincteur** dans les Interaction Layers.
6. **Add Component** > `Socket Event Reporter` sur ExtinguisherSocket :
   - Object Name : "Extincteur"

#### 4.4 Socket telephone (combiné)
1. Meme principe : creer **PhoneSocket** avec XR Socket Interactor.
2. Layer XRI : **Telephone**.
3. Le combine du telephone : XR Grab Interactable avec le meme layer **Telephone**.
4. Add `Socket Event Reporter`, Object Name : "Telephone".

---

### Etape 5 — Mains animees

#### 5.1 Importer les modeles de mains
> **Pas de modele 3D de main dans le projet actuellement.**
> Options :
> - Importer les **XR Hands** samples (com.unity.xr.hands ≥ 1.1) pour avoir les hand meshes.
> - Ou utiliser des modeles de main Mixamo/libre de droits (FBX avec rig, 2 animations : MainOuverte, MainFermee).
> - Ou creer des modeles simples (capsules) temporairement.

#### 5.2 Configuration par controleur (repeter pour gauche et droite)
1. Sous **Left Controller** (enfant du XR Origin) :
   - Creer un enfant **HandVisual_L** avec le mesh de la main gauche.
   - Ajouter un **Animator** :
     - Controller : creer un Animator Controller avec un **1D Blend Tree** :
       - Parametre : `Grip` (float)
       - 0 = animation **MainOuverte**
       - 1 = animation **MainFermee**
   - **Add Component** > `Controller Hand Animator` :
     - Select Value Action : glisser **XRI Left Interaction/Select Value** depuis les Input Actions.
     - Damp Time : **0.08**
   - Desactiver (SetActive false) le **modele de controleur** (si visible) pour ne montrer que la main.
2. Repeter symetriquement pour **Right Controller** / **HandVisual_R** / **XRI Right Interaction/Select Value**.

---

### Etape 6 — UI en VR

#### 6.1 Convertir les Canvas en World Space

Pour **chaque** Canvas (Checklist HUD, Phone Panel, Decision Panel, End Screen) :

| Champ | Valeur |
|-------|--------|
| Render Mode | **World Space** |
| Event Camera | (vide — TrackedDeviceGraphicRaycaster gere) |
| Width / Height | Ajuster (ex. 400 x 300) |
| Scale | **0.002** environ (pour que 1 px ≈ 2 mm) |
| **Add Component** | `Tracked Device Graphic Raycaster` |
| Supprimer | `Graphic Raycaster` (l'ancien composant desktop) |

#### 6.2 Phone Panel et Decision Panel
- Les positionner en World Space devant le telephone / au centre de la piece.
- S'assurer que les boutons sont cliquables avec le **Poke Interactor** (main proche) et le **Ray Interactor** (main loin).

#### 6.3 Checklist HUD (poignet)
1. Sur le Canvas Checklist :
   - **Add Component** > `Wrist HUD` :
     - Wrist Transform : glisser le **Left Controller** transform.
     - Position Offset : (0, 0.15, 0.08) — ajuster au gout.
     - Rotation Offset : (30, 180, 0).
     - Smooth Speed : 12.

#### 6.4 End Screen
- Positionner a ~1.5m devant le joueur quand il apparait (ou le scripter pour qu'il suive la camera).
- Bouton Restart : accessible avec Ray ou Poke.

---

## TABLE DE TESTS

| # | Test | Resultat attendu | OK/KO | Correctif |
|---|------|-------------------|-------|-----------|
| 1 | Grab/release extincteur 5 fois | L'extincteur suit la main au grab, retombe au release, pas de glitch | | |
| 2 | Poser l'extincteur dans le mauvais socket (telephone) | Le socket refuse (layer XRI different) | | |
| 3 | Trigger sans tenir l'extincteur | Pas de spray | | |
| 4 | Spray sans retirer la goupille | Pas de spray | | |
| 5 | Teleportation sur zone interdite (pas de Teleportation Area) | Le reticule est rouge / teleportation refusee | | |
| 6 | Marcher dans un mur (continuous move) | Le CharacterController bloque le mouvement | | |
| 7 | Scenario complet — Intervenir | Detecter feu > Alarme > Telephone 198 > Evaluer > Decision « Intervenir » > Eteindre > Ecran fin « Feu maitrise » | | |
| 8 | Scenario complet — Evacuer | Detecter feu > Alarme > Telephone 198 > Evaluer > Decision « Evacuer » > Rejoindre la sortie > Ecran fin « Evacuation reussie » | | |
| 9 | Comparaison Movement Type contre un mur : Instantaneous | L'extincteur traverse le mur | | |
| 10 | Comparaison Movement Type contre un mur : Kinematic | L'extincteur glisse contre le mur mais peut se bloquer | | |
| 11 | Comparaison Movement Type contre un mur : Velocity Tracking | L'extincteur est repousse par le mur de facon naturelle (choix retenu) | | |

---

## NOTES ORALES

### AA1.C2 — Immersion, presence, suivi 6DoF

- **Immersion** : degre de fidelite sensorielle fournie par le systeme (visuel stereoscopique, audio spatial, retour haptique). Plus le systeme remplace les stimuli reels, plus l'immersion est elevee.
- **Presence** : sentiment subjectif « d'etre la ». Resulte de l'immersion + coherence des interactions (je tends la main, l'extincteur suit).
- **6DoF (Six Degrees of Freedom)** : 3 translations (X, Y, Z) + 3 rotations (lacet, tangage, roulis). Le casque et chaque controleur sont suivis en 6DoF.
- **Tracking vs actions** :
  - Le **tracking** (inside-out cameras ou capteurs externes) donne la pose (position + orientation) du casque et des controleurs dans l'espace reel.
  - Les **actions** (grip, trigger, joystick) sont des entrees discretes ou analogiques lues par le systeme d'input.
  - XRI traduit le tracking en position de la camera et du rig, et les actions en evenements (Select, Activate, Move, Turn).
- **Camera deplacee par le tracking** : la camera XR suit la tete du joueur via le tracking. L'utilisateur ne controle pas la camera avec un joystick ; c'est son mouvement physique qui la deplace.
- **Rig deplace par la locomotion** : le XR Origin est deplace par les providers de locomotion (teleportation, continuous move). La camera reste fixe par rapport au rig, mais le rig se deplace dans le monde virtuel.

### AA1.C4 — Materiel, capteurs, chaine entree-sortie

- **Materiel** :
  - Casque VR (ex. Meta Quest 3) : ecran stereoscopique, capteurs IMU (gyroscope, accelerometre), cameras inside-out pour le tracking.
  - Controleurs : IMU + IR LEDs/tracking optique, boutons (grip, trigger, joystick, A/B/X/Y), retour haptique (moteur vibrant).
- **Chaine complete (exemple : pulveriser l'extincteur)** :
  1. **Capteur** : le joueur presse la gachette (trigger) du controleur.
  2. **Driver XR** : le runtime OpenXR lit l'etat du bouton.
  3. **Input System** : l'action « Activate » passe a `true`.
  4. **XRI** : le `XRGrabInteractable` detecte l'activation et fire l'evenement `activated`.
  5. **Script VRExtinguisherSpray** : `OnActivated()` → `triggerHeld = true` → dans Update(), si conditions remplies (tenu, goupille retiree, CanSpray), `IsSpraying = true`.
  6. **Projectiles** : `Instantiate(waterPrefab)` depuis le nozzle, `ball.linearVelocity = nozzle.forward * speed`.
  7. **Physique** : le `WaterProjectile` touche le `FireController`, appelle `ApplyExtinguisher()`.
  8. **Feedback visuel** : particules de spray VFX, flammes qui diminuent (intensite du feu baisse).
  9. **Feedback audio** : son de l'extincteur (si ajoute).
  10. **Feedback haptique** : `InputDevices.GetDeviceAtXRNode(holdingNode).SendHapticImpulse()` fait vibrer le controleur tenu.

---

## JUSTIFICATIONS DE CONCEPTION

### Teleportation + mouvement continu
- **Teleportation** : permet les deplacements rapides sans nausee (pas de vection). Essentiel pour l'accessibilite.
- **Mouvement continu** (Dynamic Move Provider, vitesse 1 m/s) : pour les ajustements fins de position (s'approcher d'un feu, viser avec l'extincteur). Vitesse basse pour limiter le mal des transports.
- Les deux sont complementaires : teleportation pour les grandes distances, mouvement continu pour le placement precis.

### Snap Turn (45 deg)
- Rotation discrete pour eviter la nausee de la rotation continue.
- 45 deg : compromis entre rapidite (peu de pas pour un demi-tour = 4 snaps) et confort.

### Mains plutot que corps complet
- Avec seulement 3 points de tracking (tete + 2 mains), un corps complet (IK) aurait des artefacts visuels (jambes qui traversent les objets, coudes mal places).
- Des mains animees (blend tree Grip) sont suffisantes pour le retour visuel de la saisie et le sentiment de presence.
- Plus leger en performance (pas d'IK solver).

### Velocity Tracking pour l'extincteur
- **Instantaneous** : teleporte l'objet → traverse les murs.
- **Kinematic** : collision partielle mais l'objet peut se bloquer.
- **Velocity Tracking** : le Rigidbody tente d'atteindre la main par sa velocite → les collisions physiques sont respectees, l'objet ne traverse pas les murs. C'est le choix retenu car l'extincteur doit interagir physiquement avec l'environnement.

---

## ACTIFS SUPPRIMES (nettoyage)

### Candidats confirmes (GUIDs non references, dossiers vides, code mort)

| Chemin | Taille | Evidence |
|--------|--------|----------|
| `Assets/script/jasser 2/` (vide) + `.meta` | 0 | Dossier vide |
| `Assets/prefab/Jasser 2/` (vide) + `.meta` | 0 | Dossier vide |
| `Assets/materials/Jasser 2/` (vide) + `.meta` | 0 | Dossier vide |
| `Assets/editor/jasser/` (vide) + `.meta` | 0 | Dossier vide |
| `Assets/editor/jasser 2/` (vide) + `.meta` | 0 | Dossier vide |
| `Assets/Samples 2/` (vide) + `.meta` | 0 | Dossier vide |
| `Assets/Scenes/JasserScene 2/` (vide) + `.meta` | 0 | Dossier vide |
| `Assets/Scenes/JasserScene 2.unity` + `.meta` | 188 Ko | GUID 4b61cf76 absent de EditorBuildSettings et des scenes |
| `Assets/script/jasser/EvacuatingNPC 2.cs` + `.meta` | ~3 Ko | Code mort (#if false), GUID 30f724fb non reference |
| `Assets/script/jasser/ExtinguisherSpray 2.cs` + `.meta` | ~3 Ko | Code mort (#if false), GUID a9031cd0 non reference |
| `Assets/script/jasser/FireController 2.cs` + `.meta` | ~3 Ko | Code mort (#if false), GUID 2059cf8c non reference |
| `Assets/script/jasser/FireManager 2.cs` + `.meta` | ~3 Ko | Code mort (#if false), GUID b61fcf0d non reference |
| `Assets/script/jasser/HeldExtinguisher 2.cs` + `.meta` | ~3 Ko | Code mort (#if false), GUID 662715a6 non reference |
| `Assets/script/jasser/PlayerMove 2.cs` + `.meta` | ~3 Ko | Code mort (#if false), GUID f151e547 non reference |
| `Assets/script/jasser/WaterProjectile 2.cs` + `.meta` | ~3 Ko | Code mort (#if false), GUID c2b3e9ae non reference |

**Espace recupere** : ~210 Ko (surtout JasserScene 2.unity)

### Candidats gardes (incertain)

| Chemin | Raison |
|--------|--------|
| `Assets/OldExtinguisher/` | Importe par faresUnderScore999 — pas mon fichier (regle 1) |
| `Assets/NamuFX/` | Proprietaire incertain — peut etre utilise par d'autres scenes |
| `Assets/fire/Free Fire VFX URP/` | Utilise dans les prefabs Fire (small/medium/big) — garde |
| `Assets/Stylize Water Texture/` | Proprietaire incertain — garde |
| Scenes demo des packs tiers | Pas mes fichiers — garde |

### Commande de suppression (un seul commit)

```bash
git rm "Assets/script/jasser 2.meta"
git rm "Assets/prefab/Jasser 2.meta"
git rm "Assets/materials/Jasser 2.meta"
git rm "Assets/editor/jasser.meta"
git rm "Assets/editor/jasser 2.meta"
git rm "Assets/Samples 2.meta"
git rm "Assets/Scenes/JasserScene 2.meta"
git rm "Assets/Scenes/JasserScene 2.unity" "Assets/Scenes/JasserScene 2.unity.meta"
git rm "Assets/script/jasser/EvacuatingNPC 2.cs" "Assets/script/jasser/EvacuatingNPC 2.cs.meta"
git rm "Assets/script/jasser/ExtinguisherSpray 2.cs" "Assets/script/jasser/ExtinguisherSpray 2.cs.meta"
git rm "Assets/script/jasser/FireController 2.cs" "Assets/script/jasser/FireController 2.cs.meta"
git rm "Assets/script/jasser/FireManager 2.cs" "Assets/script/jasser/FireManager 2.cs.meta"
git rm "Assets/script/jasser/HeldExtinguisher 2.cs" "Assets/script/jasser/HeldExtinguisher 2.cs.meta"
git rm "Assets/script/jasser/PlayerMove 2.cs" "Assets/script/jasser/PlayerMove 2.cs.meta"
git rm "Assets/script/jasser/WaterProjectile 2.cs" "Assets/script/jasser/WaterProjectile 2.cs.meta"
git commit -m "Suivi3 - cleanup unused assets"
```

---

## CODE — EXPLICATIONS PAR ETAPE

### Etape 2 : PlayerControlLock
**Fichier** : `Assets/script/jasser/PlayerControlLock.cs`
- Singleton (`Instance`), detecte VR ou desktop au demarrage.
- En VR : cherche tous les `LocomotionProvider` sous le XROrigin et les desactive/reactive.
- En desktop : controle `PlayerMove.ControlsEnabled` + `Cursor.lockState/visible`.
- `Lock()`/`Unlock()` empilables (compteur) : si deux UI sont ouvertes, il faut deux Unlock.

**Fichier** : `Assets/script/jasser/XRInteractableBridge.cs`
- Pont entre XRSimpleInteractable (VR) et Interactable (desktop).
- Ecoute `selectEntered` et appelle `Interactable.Interact()`.
- Permet de garder AlarmStation et EmergencyPhone intacts.

**Modifications** :
- `EmergencyPhone.cs` : remplace `player.ControlsEnabled`/`Cursor` par `PlayerControlLock.Instance.Lock()/Unlock()`.
- `DecisionPanel.cs` : idem.
- `FireManager.cs` : idem dans `Finish()`.
- `ExitZone.cs` : detecte aussi `XROrigin` en plus de `PlayerMove`.

### Etape 3 : VRExtinguisherSpray
**Fichier** : `Assets/script/jasser/VRExtinguisherSpray.cs`
- `[RequireComponent(typeof(XRGrabInteractable))]`
- Grip (selectEntered) → saisie, stocke le XRNode pour les haptiques.
- Trigger (activated/deactivated) → spray on/off.
- Conditions : tenu + trigger + goupille retiree + CanSpray.
- Projectiles depuis `nozzle.forward` (visee physique VR, pas de camera).
- Haptiques continues via `InputDevices.GetDeviceAtXRNode()`.

**Fichier** : `Assets/script/jasser/ExtinguisherSafetyPin.cs`
- XRGrabInteractable separe sur un enfant de l'extincteur.
- Quand saisi (selectEntered) : `IsPulled = true`, desactive le GameObject.
- Option `disablePin` pour sauter la mecanique.

### Etape 4 : SocketEventReporter
**Fichier** : `Assets/script/jasser/SocketEventReporter.cs`
- Sur le XRSocketInteractor.
- Ecoute selectEntered/selectExited → fire des evenements C# + Debug.Log.
- N'impacte pas le ScenarioState.

### Etape 5 : ControllerHandAnimator
**Fichier** : `Assets/script/jasser/ControllerHandAnimator.cs`
- Lit l'action Input System « Select Value » (grip analogique 0-1).
- Lissage exponentiel (dampTime 0.08s) sur le float Animator « Grip ».
- Blend tree : 0 = MainOuverte, 1 = MainFermee.

### Etape 6 : WristHUD
**Fichier** : `Assets/script/jasser/WristHUD.cs`
- Suit le Transform du controleur gauche avec offset et lissage.
- A placer sur le Canvas World Space de la checklist.
