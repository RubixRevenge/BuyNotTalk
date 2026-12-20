ScriptName BNT001_MatiasPlayerAliasScript extends ReferenceAlias

Quest Property DialogueFCNeon Auto Const Mandatory
Location Property CityNeonLocation Auto Const Mandatory
Quest Property DialogueUCNewAtlantis Auto Const Mandatory
Location Property CityNewAtlantisLocation Auto Const Mandatory

Quest Property DialogueHopeTown Auto Const Mandatory
Location Property HopeTownLocation Auto Const Mandatory
GameplayOption Property DiagnosticLogging Auto Const

Guard MerchantStages ProtectsFunctionLogic
Guard CarlosStage ProtectsFunctionLogic
Bool CarlosStageInFlight
Bool MerchantBusy
Bool MerchantPending

Event OnAliasInit()
    InitializeReadiness()
EndEvent

Event OnPlayerLoadGame()
    InitializeReadiness()
EndEvent

Event Actor.OnLocationChange(Actor akSender, Location akOldLoc, Location akNewLoc)
    TryApplyMerchantStages()
EndEvent

Event Quest.OnQuestStarted(Quest akSender)
    If akSender == DialogueFCNeon || akSender == DialogueUCNewAtlantis || akSender == DialogueHopeTown || akSender == Game.GetForm(0x002B2C2B) || akSender == Game.GetForm(0x0027A4F0) || akSender == Game.GetForm(0x00015358)
        TryApplyMerchantStages()
    EndIf
EndEvent

Event Quest.OnStageSet(Quest akSender, int auiStageID, int auiItemID)
    If akSender == Game.GetForm(0x000192D2) && auiStageID == 1800
        TryApplyMerchantStages()
    EndIf
EndEvent

Function InitializeReadiness()
    Quest keyDialogue = Game.GetForm(0x00015358) as Quest
    Quest tour = Game.GetForm(0x000192D2) as Quest
    Bool keyEnabled = keyDialogue != None && tour != None && (BNT007_Config_Aludra.IsEnabled() || BNT007_Config_Radley.IsEnabled() || BNT007_Config_Jasmine.IsEnabled() || BNT007_Config_Samina.IsEnabled())
    Bool neonEnabled = BNT007_Config_Matias.IsEnabled() || BNT007_Config_Kolman.IsEnabled() || BNT007_Config_Boone.IsEnabled() || BNT007_Config_Tevin.IsEnabled() || BNT007_Config_Frank.IsEnabled() || BNT007_Config_Newill.IsEnabled() || BNT007_Config_Sieghart.IsEnabled() || BNT007_Config_Saburo.IsEnabled() || BNT007_Config_Moore.IsEnabled()
    Bool newAtlantisEnabled = BNT007_Config_Anya.IsEnabled() || BNT007_Config_Cornelius.IsEnabled() || BNT007_Config_Warner.IsEnabled()

    Quest taiyo = Game.GetForm(0x0027A4F0) as Quest
    Bool veronicaEnabled = Game.IsPluginInstalled("BuyNotTalk-Veronica.esm") && taiyo != None
    Quest redMile = Game.GetForm(0x002B2C2B) as Quest
    Bool lonEnabled = BNT007_Config_Lon.IsEnabled() && redMile != None
    Bool carlosEnabled = BNT007_Config_Carlos.IsEnabled() && DialogueHopeTown != None && HopeTownLocation != None

    ; This alias owns only these readiness registrations. Reconcile the engine
    ; registrations on load, including registrations held by the BNT-006 alias.
    UnregisterForAllRemoteEvents()
    If neonEnabled || newAtlantisEnabled || carlosEnabled || lonEnabled || veronicaEnabled || keyEnabled
        If !RegisterForRemoteEvent(Game.GetPlayer(), "OnLocationChange")
            TraceDiagnostic("BNT007: player location registration failed.")
        EndIf
        If keyEnabled
            If !RegisterForRemoteEvent(keyDialogue, "OnQuestStarted")
                TraceDiagnostic("BNT014: Key quest-start registration failed.")
            EndIf
            If !RegisterForRemoteEvent(tour, "OnStageSet")
                TraceDiagnostic("BNT014: Key tour registration failed.")
            EndIf
        EndIf
        If neonEnabled
            If !RegisterForRemoteEvent(DialogueFCNeon, "OnQuestStarted")
                TraceDiagnostic("BNT007: Neon quest-start registration failed.")
            EndIf
        EndIf
        If newAtlantisEnabled
            If !RegisterForRemoteEvent(DialogueUCNewAtlantis, "OnQuestStarted")
                TraceDiagnostic("BNT007: New Atlantis quest-start registration failed.")
            EndIf
        EndIf
        If veronicaEnabled
            If !RegisterForRemoteEvent(taiyo, "OnQuestStarted")
                TraceDiagnostic("BNT013: Taiyo quest-start registration failed.")
            EndIf
        EndIf
        If lonEnabled
            If !RegisterForRemoteEvent(redMile, "OnQuestStarted")
                TraceDiagnostic("BNT013: Red Mile quest-start registration failed.")
            EndIf
        EndIf
        If carlosEnabled
            If !RegisterForRemoteEvent(DialogueHopeTown, "OnQuestStarted")
                TraceDiagnostic("BNT010: HopeTown quest-start registration failed.")
            EndIf
        EndIf
        TryApplyMerchantStages()
    EndIf
EndFunction

Function TryApplyMerchantStages()
    ; Claim work only. A concurrent readiness event requests a fresh pass.
    LockGuard MerchantStages
        If MerchantBusy
            MerchantPending = True
            Return
        EndIf
        MerchantBusy = True
    EndLockGuard
    Bool again = True
    While again
        If Game.IsPluginInstalled("BuyNotTalk-Veronica.esm")
            ApplyVeronicaStages()
        EndIf
        ApplyKeyStages()
        Actor playerRef = Game.GetPlayer()
        If playerRef.IsInLocation(CityNeonLocation) && DialogueFCNeon.IsRunning()
            ApplyNeonStages()
        ElseIf playerRef.IsInLocation(CityNewAtlantisLocation) && DialogueUCNewAtlantis.IsRunning()
            ApplyNewAtlantisStages()
        ElseIf BNT007_Config_Lon.IsEnabled()
            ApplyLonStages()
        EndIf
        LockGuard MerchantStages
            again = MerchantPending
            MerchantPending = False
            MerchantBusy = again
        EndLockGuard
    EndWhile
    TryApplyCarlosStage()
EndFunction

Function TryApplyCarlosStage()
    If !BNT007_Config_Carlos.IsEnabled() || DialogueHopeTown == None || HopeTownLocation == None
        Return
    EndIf

    LockGuard CarlosStage
        If CarlosStageInFlight || !Game.GetPlayer().IsInLocation(HopeTownLocation) || !DialogueHopeTown.IsRunning() || DialogueHopeTown.GetStageDone(400)
            Return
        EndIf
        CarlosStageInFlight = True
    EndLockGuard

    ; Keep the in-flight claim while releasing the guard before latent SetStage.
    TraceDiagnostic("BNT010: Carlos eligibility met; requesting DialogueHopeTown stage 400.")
    Bool completed = DialogueHopeTown.SetStage(400)
    LockGuard CarlosStage
        CarlosStageInFlight = False
    EndLockGuard
    If completed
        TraceDiagnostic("BNT010: DialogueHopeTown stage 400 set successfully.")
    Else
        TraceDiagnostic("BNT010: DialogueHopeTown stage 400 request failed.")
    EndIf
EndFunction

Function ApplyNewAtlantisStages()
    ; Complete only the selected actors' greetings; vanilla dialogue owns service and mission choices.
    If BNT007_Config_Anya.IsEnabled() && !DialogueUCNewAtlantis.GetStageDone(330)
        TraceDiagnostic("BNT007: Anya eligibility met; requesting DialogueUCNewAtlantis stage 330.")
        If DialogueUCNewAtlantis.SetStage(330)
            TraceDiagnostic("BNT007: DialogueUCNewAtlantis stage 330 set successfully.")
        Else
            TraceDiagnostic("BNT007: DialogueUCNewAtlantis stage 330 request failed.")
        EndIf
    EndIf

    If BNT007_Config_Cornelius.IsEnabled() && !DialogueUCNewAtlantis.GetStageDone(300)
        TraceDiagnostic("BNT008: Cornelius eligibility met; requesting DialogueUCNewAtlantis stage 300.")
        If DialogueUCNewAtlantis.SetStage(300)
            TraceDiagnostic("BNT008: DialogueUCNewAtlantis stage 300 set successfully.")
        Else
            TraceDiagnostic("BNT008: DialogueUCNewAtlantis stage 300 request failed.")
        EndIf
    EndIf

    If BNT007_Config_Warner.IsEnabled() && !DialogueUCNewAtlantis.GetStageDone(350)
        TraceDiagnostic("BNT008: Warner eligibility met; requesting DialogueUCNewAtlantis stage 350.")
        If DialogueUCNewAtlantis.SetStage(350)
            TraceDiagnostic("BNT008: DialogueUCNewAtlantis stage 350 set successfully.")
        Else
            TraceDiagnostic("BNT008: DialogueUCNewAtlantis stage 350 request failed.")
        EndIf
    EndIf
EndFunction

Function ApplyNeonStages()
    ; Stage 100 completes Boone's greeting only. Stage 101 records a completed Sky Suite purchase.
    ; MQ105 payment stages and RI02 persuasion/bribe stages are separate quest states.
    If BNT007_Config_Boone.IsEnabled() && !DialogueFCNeon.GetStageDone(100)
        TraceDiagnostic("BNT003: Boone eligibility met; requesting DialogueFCNeon stage 100.")
        If DialogueFCNeon.SetStage(100)
            TraceDiagnostic("BNT003: DialogueFCNeon stage 100 set successfully.")
        Else
            TraceDiagnostic("BNT003: DialogueFCNeon stage 100 request failed.")
        EndIf
    EndIf

    ; Stage 470 ends Tevin's greeting. Stage 475 is his separate dialogue-controlled quest acceptance.
    If BNT007_Config_Tevin.IsEnabled() && !DialogueFCNeon.GetStageDone(470)
        TraceDiagnostic("BNT004: Tevin eligibility met; requesting DialogueFCNeon stage 470.")
        If DialogueFCNeon.SetStage(470)
            TraceDiagnostic("BNT004: DialogueFCNeon stage 470 set successfully.")
        Else
            TraceDiagnostic("BNT004: DialogueFCNeon stage 470 request failed.")
        EndIf
    EndIf

    ; Stage 190 ends Frank's greeting. Stages 191/192 preserve optional Styx/history dialogue;
    ; stage 195 is the voluntary Bare Metal acceptance and must remain dialogue-controlled.
    If BNT007_Config_Frank.IsEnabled() && !DialogueFCNeon.GetStageDone(190)
        TraceDiagnostic("BNT005: Frank eligibility met; requesting DialogueFCNeon stage 190.")
        If DialogueFCNeon.SetStage(190)
            TraceDiagnostic("BNT005: DialogueFCNeon stage 190 set successfully.")
        Else
            TraceDiagnostic("BNT005: DialogueFCNeon stage 190 request failed.")
        EndIf
    EndIf

    ; Stage 310 ends Kolman's introductory flavor dialogue. It is independent
    ; of his later Jaylen Price toggle (312) and RAD03 quest offer (315).
    If BNT007_Config_Kolman.IsEnabled() && !DialogueFCNeon.GetStageDone(310)
        TraceDiagnostic("BNT002: Kolman eligibility met; requesting DialogueFCNeon stage 310.")
        If DialogueFCNeon.SetStage(310)
            TraceDiagnostic("BNT002: DialogueFCNeon stage 310 set successfully.")
        Else
            TraceDiagnostic("BNT002: DialogueFCNeon stage 310 request failed.")
        EndIf
    EndIf

    If BNT007_Config_Matias.IsEnabled() && !DialogueFCNeon.GetStageDone(350)
        TraceDiagnostic("BNT001: Matias eligibility met; requesting DialogueFCNeon stage 350.")
        If DialogueFCNeon.SetStage(350)
            TraceDiagnostic("BNT001: DialogueFCNeon stage 350 set successfully.")
        Else
            TraceDiagnostic("BNT001: DialogueFCNeon stage 350 request failed.")
        EndIf
    EndIf
    If BNT007_Config_Newill.IsEnabled() && !DialogueFCNeon.GetStageDone(220)
        TraceDiagnostic("BNT012: James Newill eligibility met; requesting DialogueFCNeon stage 220.")
        If DialogueFCNeon.SetStage(220)
            TraceDiagnostic("BNT012: DialogueFCNeon stage 220 set successfully.")
        Else
            TraceDiagnostic("BNT012: DialogueFCNeon stage 220 request failed.")
        EndIf
    EndIf

    If BNT007_Config_Sieghart.IsEnabled() && !DialogueFCNeon.GetStageDone(150)
        TraceDiagnostic("BNT012: Dietrich Sieghart eligibility met; requesting DialogueFCNeon stage 150.")
        If DialogueFCNeon.SetStage(150)
            TraceDiagnostic("BNT012: DialogueFCNeon stage 150 set successfully.")
        Else
            TraceDiagnostic("BNT012: DialogueFCNeon stage 150 request failed.")
        EndIf
    EndIf

    If BNT007_Config_Saburo.IsEnabled() && !DialogueFCNeon.GetStageDone(450)
        TraceDiagnostic("BNT012: Saburo Okadigbo eligibility met; requesting DialogueFCNeon stage 450.")
        If DialogueFCNeon.SetStage(450)
            TraceDiagnostic("BNT012: DialogueFCNeon stage 450 set successfully.")
        Else
            TraceDiagnostic("BNT012: DialogueFCNeon stage 450 request failed.")
        EndIf
    EndIf
    If BNT007_Config_Moore.IsEnabled() && !DialogueFCNeon.GetStageDone(600)
        TraceDiagnostic("BNT013: Franchesca Moore eligibility met; requesting DialogueFCNeon stage 600.")
        If DialogueFCNeon.SetStage(600)
            TraceDiagnostic("BNT013: DialogueFCNeon stage 600 set successfully.")
        Else
            TraceDiagnostic("BNT013: DialogueFCNeon stage 600 request failed.")
        EndIf
    EndIf
EndFunction

Function ApplyLonStages()
    Quest redMile = Game.GetForm(0x002B2C2B) as Quest
    Location settlement = Game.GetForm(0x002CE0C9) as Location
    If redMile == None || settlement == None || !Game.GetPlayer().IsInLocation(settlement) || !redMile.IsRunning() || redMile.GetStageDone(200)
        Return
    EndIf
    ; Paperwork precedes greeting completion and gates the Lon/Mei conversation.
    If !redMile.GetStageDone(201)
        TraceDiagnostic("BNT013: Lon Anderssen requesting DialogueRedMile stage 201.")
        If redMile.SetStage(201) && redMile.GetStageDone(201)
            TraceDiagnostic("BNT013: DialogueRedMile stage 201 set successfully.")
        Else
            TraceDiagnostic("BNT013: DialogueRedMile stage 201 request failed.")
            Return
        EndIf
    EndIf
    If !redMile.IsRunning() || !Game.GetPlayer().IsInLocation(settlement) || !redMile.GetStageDone(201) || redMile.GetStageDone(200)
        Return
    EndIf
    TraceDiagnostic("BNT013: Lon Anderssen requesting DialogueRedMile stage 200.")
    If redMile.SetStage(200) && redMile.GetStageDone(200)
        TraceDiagnostic("BNT013: DialogueRedMile stage 200 set successfully.")
    Else
        TraceDiagnostic("BNT013: DialogueRedMile stage 200 request failed.")
    EndIf
EndFunction

Function ApplyVeronicaStages()
    Quest taiyo = Game.GetForm(0x0027A4F0) as Quest
    Location store = Game.GetForm(0x0027A9A2) as Location
    If taiyo == None || store == None || !Game.GetPlayer().IsInLocation(store) || !taiyo.IsRunning()
        Return
    EndIf
    If !taiyo.GetStageDone(150)
        ; Never interfere with a vanilla start already queued by stage 100.
        If taiyo.GetStageDone(100)
            TraceDiagnostic("BNT013: Taiyo introduction already started. Leaving it to vanilla.")
            Return
        EndIf
        ReferenceAlias introCustomer = taiyo.GetAlias(4) as ReferenceAlias
        If introCustomer == None
            TraceDiagnostic("BNT013: Taiyo customer alias unavailable.")
            Return
        EndIf
        Actor customer = introCustomer.GetActorReference()
        If customer == None
            TraceDiagnostic("BNT013: Taiyo customer unavailable.")
            Return
        EndIf
        TraceDiagnostic("BNT013: Veronica Young requesting Taiyo stage 150.")
        If !taiyo.SetStage(150) || !taiyo.GetStageDone(150)
            TraceDiagnostic("BNT013: Taiyo stage 150 request failed.")
            Return
        EndIf
        customer.EvaluatePackage()
        TraceDiagnostic("BNT013: Taiyo stage 150 set successfully.")
    EndIf
    If !taiyo.IsRunning() || !Game.GetPlayer().IsInLocation(store) || !taiyo.GetStageDone(150) || taiyo.GetStageDone(200)
        Return
    EndIf
    TraceDiagnostic("BNT013: Veronica Young requesting Taiyo stage 200.")
    If taiyo.SetStage(200) && taiyo.GetStageDone(200)
        TraceDiagnostic("BNT013: Taiyo stage 200 set successfully.")
    Else
        TraceDiagnostic("BNT013: Taiyo stage 200 request failed.")
    EndIf
EndFunction

Function TraceDiagnostic(String asMessage) DebugOnly
    If DiagnosticLogging != None && DiagnosticLogging.GetValue() == 1.0
        Debug.Trace(asMessage)
    EndIf
EndFunction

; Wait for Naeva's handoff to the tour. Do not advance CF02 or start a service.
Function ApplyKeyStages()
    If !(BNT007_Config_Aludra.IsEnabled() || BNT007_Config_Radley.IsEnabled() || BNT007_Config_Jasmine.IsEnabled() || BNT007_Config_Samina.IsEnabled())
        Return
    EndIf
    Location interior = Game.GetForm(0x0001535A) as Location
    If interior == None || !Game.GetPlayer().IsInLocation(interior)
        Return
    EndIf
    Quest keyDialogue = Game.GetForm(0x00015358) as Quest
    Quest tour = Game.GetForm(0x000192D2) as Quest
    If keyDialogue == None || tour == None || !(tour.GetStageDone(1800) || tour.IsCompleted())
        Return
    EndIf
    Quest cf04 = Game.GetForm(0x0023C6F1) as Quest
    If BNT007_Config_Aludra.IsEnabled() && keyDialogue.IsRunning() && Game.GetPlayer().IsInLocation(interior) && !keyDialogue.GetStageDone(500)
        TraceDiagnostic("BNT014: Aludra requesting DialogueCFTheKey stage 500.")
        If keyDialogue.SetStage(500) && keyDialogue.GetStageDone(500)
            TraceDiagnostic("BNT014: Aludra stage 500 set successfully.")
        Else
            TraceDiagnostic("BNT014: Aludra stage 500 request failed.")
        EndIf
    EndIf
    If BNT007_Config_Radley.IsEnabled() && keyDialogue.IsRunning() && Game.GetPlayer().IsInLocation(interior) && !keyDialogue.GetStageDone(400)
        TraceDiagnostic("BNT014: Radley requesting DialogueCFTheKey stage 400.")
        If keyDialogue.SetStage(400) && keyDialogue.GetStageDone(400)
            TraceDiagnostic("BNT014: Radley stage 400 set successfully.")
        Else
            TraceDiagnostic("BNT014: Radley stage 400 request failed.")
        EndIf
    EndIf
    If BNT007_Config_Jasmine.IsEnabled() && cf04 != None && !cf04.IsCompleted() && keyDialogue.IsRunning() && Game.GetPlayer().IsInLocation(interior) && !keyDialogue.GetStageDone(300)
        TraceDiagnostic("BNT014: Jasmine requesting DialogueCFTheKey stage 300.")
        If keyDialogue.SetStage(300) && keyDialogue.GetStageDone(300)
            TraceDiagnostic("BNT014: Jasmine stage 300 set successfully.")
        Else
            TraceDiagnostic("BNT014: Jasmine stage 300 request failed.")
        EndIf
    EndIf
    If BNT007_Config_Samina.IsEnabled() && keyDialogue.IsRunning() && Game.GetPlayer().IsInLocation(interior) && !keyDialogue.GetStageDone(800)
        TraceDiagnostic("BNT014: Samina requesting DialogueCFTheKey stage 800.")
        If keyDialogue.SetStage(800) && keyDialogue.GetStageDone(800)
            TraceDiagnostic("BNT014: Samina stage 800 set successfully.")
        Else
            TraceDiagnostic("BNT014: Samina stage 800 request failed.")
        EndIf
    EndIf
EndFunction
