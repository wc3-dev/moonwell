-- Moonwell's Lua for a development build only, linked after moonwell.lua (decisions 262 and 263): ended objects kept
-- weakly, the game's handles counted as natives make and destroy them, the line that made a timer, the profiler's
-- timing of the map's own reactions, and the loop guard. A release build links none of it.

-- Ended objects, kept weakly with the time each ended, and canaries, so that only an object that outlived a full
-- collection counts: the collector runs on what is made, not on time (game facts, 11-10).
--
-- One canary collected is not enough. Lua 5.3's collector is incremental: an object that ends after the collection has
-- marked it as live survives that collection, while a canary made after the object ended is never marked and goes in
-- it. So a canary is made only after an earlier one was seen collected, and carries that one's time as its base: the
-- collection that took the earlier one was over or in its sweep when the later one was made (an object made in a sweep
-- is of the colour the sweep leaves alone), so the later one goes in the next collection, which began after every
-- object that ended before the earlier one was made. An object counts once a canary has been collected whose base is
-- later than its end, and a minute has passed.
local heldObjects, heldCanaries, canaryTimes, canaryBases, seenAt, confirmedAt, heldSummary, heldCounted

function MoonwellHeldReset()
  heldObjects = setmetatable({}, { __mode = "k" })
  heldCounted = setmetatable({}, { __mode = "k" })
  heldCanaries = setmetatable({}, { __mode = "k" })
  canaryTimes = {}
  canaryBases = {}
  seenAt = -math.huge
  confirmedAt = -math.huge
  heldSummary = ""
end
MoonwellHeldReset()

function MoonwellHeldAdd(obj, now)
  heldObjects[obj] = now
end

function MoonwellHeldCanary(now)
  heldCanaries[{}] = now
  canaryTimes[#canaryTimes + 1] = now
  canaryBases[#canaryBases + 1] = seenAt
end

-- "Footman 120, Rage 30": the most first, then by name, at most five, as Leaks.Kinds writes them. more holds, for a name,
-- how many objects hang from those counted ("Footman 24 with 78 held through them").
local function kinds(counts, more)
  local names = {}
  for name in pairs(counts) do names[#names + 1] = name end
  table.sort(names, function (a, b)
    if counts[a] ~= counts[b] then return counts[a] > counts[b] end
    return a < b
  end)
  local parts = {}
  for i = 1, math.min(5, #names) do
    parts[i] = names[i] .. " " .. counts[names[i]]
    local hanging = more and more[names[i]]
    if hanging then parts[i] = parts[i] .. " with " .. hanging .. " held through them" end
  end
  local text = table.concat(parts, ", ")
  if #names > 5 then text = text .. " and " .. (#names - 5) .. " other kinds" end
  return text
end

function MoonwellHeldCount(now, age)
  local present = {}
  for _, at in pairs(heldCanaries) do present[at] = true end
  local keptTimes, keptBases = {}, {}
  for i = 1, #canaryTimes do
    local at = canaryTimes[i]
    if present[at] then
      keptTimes[#keptTimes + 1] = at
      keptBases[#keptBases + 1] = canaryBases[i]
    else
      if at > seenAt then seenAt = at end
      if canaryBases[i] > confirmedAt then confirmedAt = canaryBases[i] end
    end
  end
  canaryTimes, canaryBases = keptTimes, keptBases
  local counts, total = {}, 0
  heldCounted = setmetatable({}, { __mode = "k" })
  for obj, ended in pairs(heldObjects) do
    if ended < confirmedAt and now - ended >= age then
      total = total + 1
      heldCounted[obj] = true
      local name = System.typeof(getmetatable(obj)):getName()
      counts[name] = (counts[name] or 0) + 1
    end
  end
  heldSummary = kinds(counts)
  return total
end

function MoonwellHeldSummary()
  return heldSummary
end

-- "held by Map.Pages 300, Moonwell.KnownUnits.removed 9": the tables that hold the objects the last count found, each named by
-- the shortest path of keys from the globals, as a walk over every table reachable from _G finds them (J184). The walk
-- goes into a counted object only after the tables outside them are done, so what hangs from one (a unit's components)
-- is named under the holder of the unit: "Map.Units 24 with 78 held through them". A function is walked through its
-- upvalues (debug.getupvalue), so an object a closure holds is named by the table that holds the closure, and a bounded
-- walk as the seen set visits each table or function once. Where there is no debug library (the game's Lua has none) a
-- closure's upvalues are not seen, and nor is a local; those objects are said to "may be held", as the walk cannot say
-- they are, and a collection the game has yet to make may take them. "" when the last count found none.
function MoonwellHeldHolders()
  local left = 0
  for _ in pairs(heldCounted) do left = left + 1 end
  if left == 0 then return "" end
  local parentOf, keyOf = {}, {}
  local seen = { [_G] = true, [heldObjects] = true, [heldCanaries] = true, [heldCounted] = true }
  local getupvalue = type(debug) == "table" and debug.getupvalue or nil
  local queue, head = { _G }, 1
  local holderOf = {}
  local counted, entered = {}, 0
  local function visit(t, parent, key)
    local kind = type(t)
    if (kind == "table" or (kind == "function" and getupvalue)) and not seen[t] then
      seen[t] = true
      parentOf[t], keyOf[t] = parent, key
      queue[#queue + 1] = t
    end
  end
  local function found(obj, holder)
    if holderOf[obj] == nil then
      holderOf[obj] = holder
      left = left - 1
      counted[#counted + 1] = obj
    end
  end
  while true do
    while head <= #queue do
      local t = queue[head]
      head = head + 1
      if type(t) == "function" then
        local i = 1
        while true do
          local name, v = getupvalue(t, i)
          if name == nil then break end
          if heldCounted[v] then found(v, t) else visit(v, t, "(upvalue " .. name .. ")") end
          i = i + 1
        end
      else
        local mt = getmetatable(t)
        local mode = type(mt) == "table" and rawget(mt, "__mode") or ""
        local weakKeys = type(mode) == "string" and string.find(mode, "k", 1, true) ~= nil
        local weakValues = type(mode) == "string" and string.find(mode, "v", 1, true) ~= nil
        for k, v in next, t do
          if not weakKeys then
            if heldCounted[k] then found(k, t) else visit(k, t, nil) end
          end
          if not weakValues then
            if heldCounted[v] then found(v, t) else visit(v, t, k) end
          end
        end
        if type(mt) == "table" then visit(mt, t, nil) end
      end
    end
    -- The tables outside the counted objects are done: go into the next counted object found, for those still unfound.
    if left <= 0 or entered >= #counted then break end
    entered = entered + 1
    local obj = counted[entered]
    if type(obj) == "table" then
      seen[obj] = true
      queue[#queue + 1] = obj
    end
  end
  -- The holder outside every counted object that an object hangs from, and whether it hangs through counted objects.
  local function rootOf(holder)
    local at, hanging = holder, false
    while true do
      while heldCounted[at] do
        hanging = true
        at = holderOf[at]
      end
      local top, via = at, nil
      while true do
        local parent = parentOf[top]
        if parent == nil then break end
        if heldCounted[parent] then
          via = parent
          break
        end
        top = parent
      end
      if via == nil then return at, hanging end
      hanging = true
      at = holderOf[via]
    end
  end
  local names, counts, more = {}, {}, {}
  local function nameOf(holder)
    local name = names[holder]
    if name == nil then
      local parts, at = {}, holder
      while at ~= _G and at ~= nil do
        local key = keyOf[at]
        table.insert(parts, 1, type(key) == "string" and key or "[]")
        at = parentOf[at]
      end
      name = table.concat(parts, "."):gsub("%.%[%]", "[]")
      if name == "" then name = "_G" end
      names[holder] = name
    end
    return name
  end
  for obj, holder in pairs(holderOf) do
    local root, hanging = rootOf(holder)
    local name = nameOf(root)
    if hanging then
      more[name] = (more[name] or 0) + 1
    else
      counts[name] = (counts[name] or 0) + 1
    end
  end
  local result = ""
  if next(counts) ~= nil then result = "held by " .. kinds(counts, more) end
  if left > 0 then
    local may = left .. " may be held where the walk cannot see"
    result = (result ~= "" and result .. "; " .. may) or may
  end
  return result
end

-- The game's handles, counted as made and destroyed: each native that makes a handle of a kind that leaks is wrapped
-- once, at the start, and so is the one that destroys it. Natives are called as globals, so every call is seen, the
-- map's and Moonwell's. A text tag is left out, as the game destroys one with a lifespan by itself.
local handleKinds = {
  { "location", { "Location", "GetUnitLoc", "GetRectCenter", "GetSpellTargetLoc", "GetOrderPointLoc", "GetCameraTargetPositionLoc", "GetCameraEyePositionLoc", "GetStartLocationLoc", "CameraSetupGetDestPositionLoc", "GetUnitRallyPoint", "BlzGetTriggerPlayerMousePosition" }, { "RemoveLocation" } },
  { "group", { "CreateGroup" }, { "DestroyGroup" } },
  { "force", { "CreateForce" }, { "DestroyForce" } },
  { "rect", { "Rect", "RectFromLoc", "GetWorldBounds" }, { "RemoveRect" } },
  { "region", { "CreateRegion" }, { "RemoveRegion" } },
  { "effect", { "AddSpecialEffect", "AddSpecialEffectLoc", "AddSpecialEffectTarget", "AddSpellEffect", "AddSpellEffectLoc", "AddSpellEffectById", "AddSpellEffectByIdLoc", "AddSpellEffectTarget", "AddSpellEffectTargetById" }, { "DestroyEffect" } },
  { "lightning", { "AddLightning", "AddLightningEx" }, { "DestroyLightning" } },
  { "image", { "CreateImage" }, { "DestroyImage" } },
  { "timer", { "CreateTimer" }, { "DestroyTimer" } },
  { "trigger", { "CreateTrigger" }, { "DestroyTrigger" } },
  { "condition", { "Condition", "Filter", "And", "Or", "Not" }, { "DestroyCondition", "DestroyFilter", "DestroyBoolExpr" } },
}

-- The check of Local.For: the natives that Moonwell's worlds reach and that make a handle (guardMade) or change the
-- game (guardChanged), by their tags, are wrapped as well, and one called while a Local.For action runs is reported at
-- the map's line inside the block (Local.Changed), as only this machine makes the change. A native both jobs want gets
-- one wrapper. LocalGuardListTests keeps the lists in step with the worlds. Left out, as Moonwell calls them on one
-- machine on purpose:
--   CreateTextTag: one player's floating text is made on their machine only (decision 201)
--   DestroyTextTag: ends a text made on this machine only (decision 201)
--   SetCineModeVolumeGroupsBJ: a cinematic changes only its watchers' sound mix (decision 208)
--   BlzFrameClick: opens a dialog of the game's top bar on one player's screen (J162)
--   Preloader: reads a player's file on that player's machine; what it holds is shared after
--   BlzSetAbilityTooltip: a tooltip Preloader reads a player's file through, on that machine
--   BlzSetAbilityExtendedTooltip: the same
--   MoveLocation: moves the location Moonwell reads heights through (Terrain.LocalHeight, inside Local.For); its place
--     is read back only by GetLocationZ, which is machine-local anyway
local guardMade = {
  "AddLightningEx", "AddSpecialEffect", "AddSpecialEffectTarget", "AddWeatherEffect", "BlzCreateFrame",
  "BlzCreateFrameByType", "BlzFrameGetChild", "BlzFrameGetParent", "BlzGetFrameByName", "BlzGetOriginFrame",
  "BlzTriggerRegisterFrameEvent", "BlzTriggerRegisterPlayerKeyEvent", "BlzTriggerRegisterPlayerSyncEvent",
  "CreateBlightedGoldmine", "CreateCameraSetup", "CreateDestructable", "CreateDestructableZ", "CreateFogModifierRadius",
  "CreateFogModifierRect", "CreateForce", "CreateGroup", "CreateImage", "CreateItem", "CreateLeaderboard", "CreateMinimapIcon", "CreateMinimapIconOnUnit",
  "CreateMultiboard", "CreateQuest", "CreateRegion", "CreateSound", "CreateTimer", "CreateTimerDialog", "CreateTrigger",
  "CreateUnit",
  "CustomDefeatBJ", "CustomVictoryBJ", "DialogAddButton", "DialogCreate", "GetWorldBounds", "InitGameCache", "Location",
  "MultiboardGetItem", "QuestCreateItem", "Rect", "RemovePlayerPreserveUnitsBJ", "TerrainDeformCrater",
  "TerrainDeformRandom", "TerrainDeformRipple",
  "TerrainDeformWave", "TriggerAddAction", "TriggerRegisterDeathEvent", "TriggerRegisterDialogButtonEvent",
  "TriggerRegisterEnterRegion", "TriggerRegisterGameEvent", "TriggerRegisterLeaveRegion",
  "TriggerRegisterPlayerAllianceChange", "TriggerRegisterPlayerChatEvent", "TriggerRegisterPlayerEvent",
  "TriggerRegisterPlayerStateEvent", "TriggerRegisterPlayerUnitEvent", "TriggerRegisterUnitEvent"
}
local guardChanged = {
  "AddHeroXP", "AddItemToStock", "AddUnitAnimationProperties", "AttachSoundToUnit", "BlzCameraSetupSetCameraType",
  "BlzEndUnitAbilityCooldown", "BlzLoadTOCFile", "BlzPauseUnitEx", "BlzPlaySpecialEffect", "BlzQueueImmediateOrderById",
  "BlzQueuePointOrderById", "BlzQueueSpecialEffectAnimation", "BlzQueueTargetOrderById", "BlzRemoveEffect",
  "BlzSetAbilityIntegerLevelField", "BlzSetAbilityPosX", "BlzSetAbilityPosY", "BlzSetAbilityRealLevelField",
  "BlzSetEventAttackType", "BlzSetEventDamage", "BlzSetEventDamageType", "BlzSetEventWeaponType",
  "BlzSetHeroProperName", "BlzSetItemExtendedTooltip", "BlzSetItemName", "BlzSetItemTooltip",
  "BlzSetUnitAbilityCooldown", "BlzSetUnitAbilityManaCost", "BlzSetUnitArmor",
  "BlzSetUnitAttackCooldown", "BlzSetUnitBaseDamage", "BlzSetUnitDiceNumber", "BlzSetUnitDiceSides",
  "BlzSetUnitFacingEx", "BlzSetUnitIntegerField", "BlzSetUnitMaxHP", "BlzSetUnitMaxMana", "BlzSetUnitName",
  "BlzSetUnitRealField", "BlzSetUnitWeaponBooleanField", "BlzSetUnitWeaponRealField", "BlzSpecialEffectAddSubAnimation",
  "BlzSpecialEffectClearSubAnimations", "BlzSpecialEffectRemoveSubAnimation", "BlzStartUnitAbilityCooldown",
  "BlzUnitClearOrders", "BlzUnitDisableAbility", "BlzUnitHideAbility", "CripplePlayer", "DestroyEffect", "DestroyFogModifier", "DestroyForce",
  "DestroyGroup", "DestroyImage", "DestroyLeaderboard", "DestroyLightning", "DestroyMinimapIcon", "DestroyMultiboard",
  "DestroyQuest", "DestroyTimer", "DestroyTimerDialog", "DestroyTrigger", "DestructableRestoreLife", "DialogDestroy",
  "DialogDisplay", "DialogSetMessage", "DisableTrigger",
  "EnumDestructablesInRect", "EnumItemsInRect", "FlushGameCache",
  "FlushStoredBoolean", "FlushStoredInteger", "FlushStoredMission", "FlushStoredReal", "FlushStoredString",
  "FogEnable", "FogMaskEnable", "FogModifierStart", "FogModifierStop", "ForceAddPlayer", "GetRandomInt", "GetRandomReal", "GroupClear",
  "GroupEnumUnitsInRange", "GroupEnumUnitsInRect", "GroupEnumUnitsOfPlayer", "GroupRemoveUnit", "IssueBuildOrderById",
  "IssueImmediateOrder", "IssueImmediateOrderById", "IssueNeutralImmediateOrderById", "IssuePointOrder",
  "IssuePointOrderById", "IssueTargetOrder", "IssueTargetOrderById", "KillDestructable", "KillSoundWhenDone",
  "KillUnit", "LeaderboardAddItem", "LeaderboardRemovePlayerItem", "LeaderboardSetItemLabel",
  "LeaderboardSetItemValue", "LeaderboardSetLabel", "LeaderboardSetSizeByItemCount", "LeaderboardSetStyle",
  "LeaderboardSortItemsByValue", "MoveLightningEx", "MultiboardReleaseItem", "MultiboardSetColumnCount",
  "MultiboardSetItemIcon", "MultiboardSetItemStyle", "MultiboardSetItemValue", "MultiboardSetItemValueColor",
  "MultiboardSetItemWidth", "MultiboardSetRowCount", "MultiboardSetTitleText", "PauseTimer", "PauseUnit",
  "PlayerSetLeaderboard", "QuestItemSetCompleted", "QuestItemSetDescription", "QuestSetCompleted",
  "QuestSetDescription", "QuestSetDiscovered", "QuestSetEnabled", "QuestSetFailed", "QuestSetIconPath",
  "QuestSetRequired", "QuestSetTitle", "QueueDestructableAnimation", "QueueUnitAnimation", "RecycleGuardPosition", "RegionAddCell",
  "RegionAddRect", "RemoveDestructable", "RemoveItem", "RemoveItemFromStock", "RemoveRect", "RemoveRegion",
  "RemoveUnit", "RemoveWeatherEffect", "ReviveHero", "SaveGameCache", "SelectHeroSkill", "SetBlight", "SetBlightRect",
  "SetDestructableAnimation", "SetDestructableAnimationSpeed", "SetDestructableInvulnerable", "SetDestructableLife",
  "SetDestructableMaxLife", "SetDestructableOccluderHeight", "SetDestructableVertexColor", "SetDoodadAnimation",
  "SetDoodadAnimationRect", "SetFloatGameState", "SetHeroAgi", "SetHeroInt", "SetHeroLevel", "SetHeroStr", "SetHeroXP",
  "SetImageAboveWater", "SetImageColor", "SetImagePosition", "SetImageRenderAlways", "SetImageType", "SetItemCharges",
  "SetItemPlayer", "SetItemPosition",
  "SetItemVisible", "SetPlayerAbilityAvailable", "SetPlayerAlliance", "SetPlayerColor", "SetPlayerController",
  "SetPlayerName", "SetPlayerState", "SetPlayerTeam", "SetPlayerTechMaxAllowed", "SetPlayerTechResearched", "SetRect",
  "SetResourceAmount", "SetSoundDuration", "SetSoundParamsFromLabel", "SetTerrainPathable", "SetTerrainType",
  "SetTimeOfDayScale", "SetUnitAbilityLevel", "SetUnitAcquireRange", "SetUnitAnimation", "SetUnitAnimationByIndex",
  "SetUnitColor", "SetUnitExploded", "SetUnitFacing", "SetUnitFlyHeight", "SetUnitInvulnerable", "SetUnitMoveSpeed",
  "SetUnitOwner", "SetUnitPathing", "SetUnitPosition", "SetUnitPropWindow", "SetUnitScale", "SetUnitState", "SetUnitTimeScale",
  "SetUnitVertexColor", "SetUnitX", "SetUnitY", "SetWaterBaseColor", "SetWidgetLife", "ShowDestructable", "ShowUnit", "StartMeleeAI",
  "StoreBoolean", "StoreInteger", "StoreReal", "StoreString", "SuspendTimeOfDay", "TimerDialogSetTimeColor",
  "TimerDialogSetTitle", "TimerDialogSetTitleColor", "TimerStart", "UnitAddAbility", "UnitAddItem", "UnitAddSleep",
  "UnitAddType", "UnitApplyTimedLife", "UnitCanSleep", "UnitCountBuffsEx", "UnitDamageTarget", "UnitDropItemSlot",
  "UnitEquipItem", "UnitExtendedInventorySize", "UnitHasItem", "UnitMakeAbilityPermanent", "UnitModifySkillPoints",
  "UnitRemoveAbility", "UnitRemoveBuffs", "UnitRemoveBuffsEx", "UnitRemoveItem", "UnitRemoveType", "UnitResetCooldown",
  "UnitStripHeroLevel", "UnitUnequipItem", "UnitUseItem", "UnitUseItemPoint", "UnitUseItemTarget",
}

local handlesMade, handlesDestroyed = {}, {}
local handlesInstalled = false

-- One wrapper a native, doing each job asked of it: count a made handle of a kind, count a destroyed one, report a call
-- inside Local.For with what. A native gives at most one value.
local function wrap(native, madeKind, destroyedKind, what)
  local original = _G[native]
  if type(original) ~= "function" then return end
  local block = Moonwell.Local
  if madeKind == nil and destroyedKind == nil then
    _G[native] = function (...)
      if block.Depth > 0 then block.Changed(what) end
      return original(...)
    end
    return
  end
  _G[native] = function (handle, ...)
    if what ~= nil and block.Depth > 0 then block.Changed(what) end
    if destroyedKind ~= nil and handle ~= nil then handlesDestroyed[destroyedKind] = handlesDestroyed[destroyedKind] + 1 end
    local result = original(handle, ...)
    if madeKind ~= nil and result ~= nil then handlesMade[madeKind] = handlesMade[madeKind] + 1 end
    return result
  end
end

function MoonwellHandlesInstall()
  if handlesInstalled then return end
  handlesInstalled = true
  local jobs, order = {}, {}
  local function job(native)
    if jobs[native] == nil then
      jobs[native] = {}
      order[#order + 1] = native
    end
    return jobs[native]
  end
  for _, kind in ipairs(handleKinds) do
    local name = kind[1]
    handlesMade[name], handlesDestroyed[name] = 0, 0
    for _, native in ipairs(kind[2]) do job(native).made = name end
    for _, native in ipairs(kind[3]) do job(native).destroyed = name end
  end
  for _, native in ipairs(guardMade) do job(native).what = native .. " made a handle" end
  for _, native in ipairs(guardChanged) do job(native).what = native .. " changed the game" end
  for _, native in ipairs(order) do
    local j = jobs[native]
    wrap(native, j.made, j.destroyed, j.what)
  end
end

-- "trigger 120, effect 40, location 12": the kinds with handles alive (made less destroyed), the most first.
function MoonwellHandlesLine()
  local counts = {}
  for name, made in pairs(handlesMade) do
    local alive = made - handlesDestroyed[name]
    if alive ~= 0 then counts[name] = alive end
  end
  return kinds(counts)
end

-- The script line of the code that called the method this is written in (a timer's After or Every), read from the stack
-- with error's position: 2.4 us (game facts, 11-10). 0 when none is found.
function MoonwellMadeLine()
  local _, position = pcall(error, "", 4)
  local digits = type(position) == "string" and string.match(position, ":(%d+): $")
  return digits and tonumber(digits) or 0
end

-- "Spells/Rage.cs:12" for a script line, or "" for none (Moonwell's own code is not marked).
function MoonwellLineName(line)
  return MoonwellLocationOf(line) or ""
end

-- The profiler's timing of the map's reactions: while it runs, every method of a map's class whose name starts with On
-- is wrapped where the class defines it, so a call through any object of the class or its subclasses is timed; stopping
-- puts every one back. A class seen while it runs is wrapped then. The walk up a class's bases stops at Moonwell's own
-- (namespace Moonwell, and the generated Moonwell.Objects) and System's; the spell templates of Moonwell.Spells are timed.
local profileClasses = {}
local profileWrapped = nil

-- The debug world's clock, os.clock in the game, as the profiler's C# reads it.
local function clock()
  return Moonwell.DebugSession.Clock()
end

local function isMapClass(class)
  local name = rawget(class, "__name__")
  if type(name) ~= "string" then return false end
  return string.match(name, "^Moonwell%.[^%.]+$") == nil
    and string.sub(name, 1, 17) ~= "Moonwell.Objects."
    and string.sub(name, 1, 7) ~= "System."
end

local function shortName(class)
  local name = rawget(class, "__name__")
  return string.match(name, "([^%.%+]+)$") or name
end

local function finish(entry, started, ...)
  Moonwell.Profiler.Record(entry, clock() - started)
  return ...
end

local function wrapClass(class)
  local c = class
  while c ~= nil and isMapClass(c) do
    if profileWrapped[c] == nil then
      local originals = {}
      profileWrapped[c] = originals
      for key, value in pairs(c) do
        if type(key) == "string" and type(value) == "function" and string.sub(key, 1, 2) == "On" then
          originals[key] = value
        end
      end
      for key, original in pairs(originals) do
        local entry = Moonwell.Profiler.EntryOf(shortName(c) .. "." .. key)
        rawset(c, key, function (...)
          return finish(entry, clock(), original(...))
        end)
      end
    end
    c = getmetatable(c)
  end
end

function MoonwellProfileSeen(obj)
  local class = getmetatable(obj)
  if class == nil or profileClasses[class] then return end
  profileClasses[class] = true
  if profileWrapped ~= nil then wrapClass(class) end
end

function MoonwellProfileStart()
  if profileWrapped ~= nil then return end
  profileWrapped = {}
  for class in pairs(profileClasses) do wrapClass(class) end
end

function MoonwellProfileStop()
  if profileWrapped == nil then return end
  for class, originals in pairs(profileWrapped) do
    for key, original in pairs(originals) do rawset(class, key, original) end
  end
  profileWrapped = nil
end

-- The loop guard. Nothing ends a Lua call that runs on (game facts, 10-25), so a development build writes MoonwellLoop()
-- at the start of every loop body of the map's own code (LineMarks in Moonwell.Build): a call a turn, 29 ns (game facts,
-- 10-12). It counts the turns run while the game's time stands still, reading the time every 100,000 turns; at 100
-- such steps, 10,000,000 turns in one instant, Moonwell.LoopGuard.Stop raises an error at the loop's line. An empty loop
-- of that many turns has frozen the game for a second, so no honest loop gets there. The time is the game's own, the same
-- on every machine, and Local.For holds the count while its action runs, so every machine stops a loop at the same turn.
local loopStep, loopSteps = 100000, 100
local loopTurns, loopStepsRun, loopInstant
local heldTurns, heldStepsRun, heldInstant

function MoonwellLoopReset()
  loopTurns, loopStepsRun, loopInstant = 0, 0, nil
end
MoonwellLoopReset()

function MoonwellLoop()
  loopTurns = loopTurns + 1
  if loopTurns < loopStep then return end
  loopTurns = 0
  -- Static setup that runs while the script loads can loop before Moonwell's classes are there: one instant, then.
  local session = Moonwell and Moonwell.DebugSession
  local now = session and session.GameNow() or 0
  if now ~= loopInstant then
    loopInstant, loopStepsRun = now, 0
    return
  end
  loopStepsRun = loopStepsRun + 1
  if loopStepsRun < loopSteps then return end
  loopStepsRun = 0
  Moonwell.LoopGuard.Stop()
end

function MoonwellLoopHold()
  heldTurns, heldStepsRun, heldInstant = loopTurns, loopStepsRun, loopInstant
end

function MoonwellLoopRelease()
  loopTurns, loopStepsRun, loopInstant = heldTurns, heldStepsRun, heldInstant
end
