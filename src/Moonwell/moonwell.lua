-- Moonwell's Lua helpers, loaded after the core system. MoonwellOverrides(obj, name, baseType): whether a class
-- between obj's class and baseType's (a System.Type; its class table is [1]) defines name itself.
function MoonwellOverrides(obj, name, baseType)
  local base = baseType[1]
  local cls = getmetatable(obj)
  while cls ~= nil and cls ~= base do
    if rawget(cls, name) ~= nil then return true end
    cls = getmetatable(cls)
  end
  return false
end

-- MoonwellField(obj, id, kind): the value of an object field of obj's class, read from MoonwellObjectValues, which the
-- build appends to the script with the fields the map's code reads of each class it uses. Its getters in the objects'
-- library call it. kind is "value"; "levels", a table with get(level) and getCount(); "list", a table with getCount(),
-- Contains(T) and an Add, Append, At, Clear, Remove, Replace and Set that do nothing; "ref", a table with Is(T), IsNone() and a Set and Clear that do nothing; or
-- "reflevels", a table with get(level), which gives a "ref", and getCount(). A class's
-- values are found by its full name, walking up its bases to the first class that has an entry; the build writes one
-- for every class it uses, so that is the class itself. They are kept on the class table.
local valuesKey = {}

local function nothing() end

local function idOf(T)
  return Moonwell.ObjectTypes.IdOf(T)
end

local levelsTable = { __index = {
  get = function (self, level) return self[level] end,
  getCount = function (self) return #self end,
} }

local listTable = { __index = {
  getCount = function (self) return #self end,
  Contains = function (self, T)
    local id = idOf(T)
    for i = 1, #self do
      if self[i] == id then return true end
    end
    return false
  end,
  -- CSharp.lua numbers the overloads of a name in the order ObjectList declares them: Add<T> is Add, Add(id) Add1.
  Contains1 = function (self, id)
    for i = 1, #self do
      if self[i] == id then return true end
    end
    return false
  end,
  Add = nothing,
  Add1 = nothing,
  Clear = nothing,
  Remove = nothing,
  Remove1 = nothing,
  Append = nothing,
  Append1 = nothing,
  -- A level's list: what the game's constructor does to it does nothing here either.
  At = function (self) return self end,
  Replace = nothing,
  -- CSharp.lua names Set's overloads by their order in ObjectList: Set<T1> is Set, Set<T1, T2> Set1, up to Set11.
  Set = nothing,
  Set1 = nothing,
  Set2 = nothing,
  Set3 = nothing,
  Set4 = nothing,
  Set5 = nothing,
  Set6 = nothing,
  Set7 = nothing,
  Set8 = nothing,
  Set9 = nothing,
  Set10 = nothing,
  Set11 = nothing,
} }

local refTable = { __index = {
  Is = function (self, T) return self[1] == idOf(T) end,
  Is1 = function (self, id) return self[1] == id end,
  IsNone = function (self) return self[1] == nil or self[1] == 0 end,
  Set = nothing,
  Set1 = nothing,
  Clear = nothing,
} }

local function valuesOf(obj)
  local class = getmetatable(obj)
  local values = rawget(class, valuesKey)
  if values ~= nil then return values end
  local found = class
  while found ~= nil and values == nil do
    local name = rawget(found, "__name__")
    if name ~= nil then
      -- A nested class's name has + before its own name; the build names it with a dot.
      values = MoonwellObjectValues[(string.gsub(name, "%+", "."))]
    end
    found = getmetatable(found)
  end
  if values == nil then
    error("Moonwell: the build wrote no object values for " .. tostring(rawget(class, "__name__")))
  end
  rawset(class, valuesKey, values)
  return values
end

-- "reflevels": the ids of the levels' references, level 1 first (0 for none); get(level) gives that level's "ref" table.
local refLevelsTable = { __index = {
  get = function (self, level)
    return setmetatable({ self[level] or 0 }, refTable)
  end,
  getCount = function (self) return #self end,
  -- Set<T>() for every level: CSharp.lua's name for Levels' only Set; it does nothing here, as a level's own Set does.
  Set = nothing,
} }

function MoonwellField(obj, id, kind)
  local values = valuesOf(obj)
  local value = values[id]
  if kind == "value" then return value end
  if kind == "reflevels" then
    if value == nil then
      value = {}
      values[id] = value
    end
    if getmetatable(value) == nil then
      setmetatable(value, refLevelsTable)
    end
    return value
  end
  if kind == "ref" then
    if type(value) ~= "table" then
      value = setmetatable({ value or 0 }, refTable)
      values[id] = value
    end
    return value
  end
  if value == nil then
    value = {}
    values[id] = value
  end
  if getmetatable(value) == nil then
    setmetatable(value, kind == "levels" and levelsTable or listTable)
  end
  return value
end

-- Where errors happened. The build appends MoonwellLines, a table from the script's lines to C# files and lines (LineTable in
-- Moonwell.Build): files lists the marked files, and map holds triples in script order (the line as the difference from the
-- previous triple's, the file's number or 0 for none, the C# line). CoreSystem calls an exception's traceback where it is
-- thrown and in try's handler, before the stack unwinds; this one reads the stack with error's position, which
-- pcall(error, "", level) gives without the debug library, and keeps the C# locations, innermost first, one a line, at most
-- eight. MoonwellWhere(e) gives them to Errors.Where. A Lua error's message loses its position in war3map.lua, which stands in
-- for the locations when none is found (an error in Moonwell's or CoreSystem's own Lua). Nothing here may break the report: the
-- reading runs under pcall, and a table that fails to load is read again at the next error.
local lineStarts, lineFiles, lineNumbers

local function loadLines()
  local starts, files, numbers = {}, {}, {}
  local lines = MoonwellLines
  if type(lines) == "table" and type(lines.map) == "string" then
    local line, count, k, triple = 0, 0, 0, {}
    for number in string.gmatch(lines.map, "%d+") do
      k = k + 1
      triple[k] = tonumber(number)
      if k == 3 then
        line = line + triple[1]
        count = count + 1
        starts[count] = line
        files[count] = lines.files[triple[2]]
        numbers[count] = triple[3]
        k = 0
      end
    end
  end
  lineStarts, lineFiles, lineNumbers = starts, files, numbers
end

local function locationOf(line)
  if lineStarts == nil then loadLines() end
  local low, high, found = 1, #lineStarts, 0
  while low <= high do
    local middle = (low + high) // 2
    if lineStarts[middle] <= line then
      found = middle
      low = middle + 1
    else
      high = middle - 1
    end
  end
  local file = lineFiles[found]
  if file == nil then return nil end
  return file .. ":" .. lineNumbers[found]
end

-- The C# location of a script line, "Spells/Rage.cs:12", or nil; the debug tools' Lua names timers with it.
function MoonwellLocationOf(line)
  return locationOf(line)
end

local maxLevels = 32
local maxLocations = 8

local function stackLocations()
  local found, count, last = {}, 0, nil
  for level = 2, maxLevels do
    local _, position = pcall(error, "", level)
    local digits = type(position) == "string" and string.match(position, ":(%d+): $")
    local location = digits and locationOf(tonumber(digits))
    if location ~= nil and location ~= last then
      count = count + 1
      found[count] = location
      last = location
      if count == maxLocations then break end
    end
  end
  return table.concat(found, "\n")
end

local function withoutPosition(message)
  if type(message) ~= "string" then return message end
  return string.match(message, '^%[string "war3map%.lua"%]:%d+: (.*)$')
    or string.match(message, "^war3map%.lua:%d+: (.*)$")
    or message
end

local function scriptPosition(message)
  if type(message) ~= "string" then return nil end
  local line = string.match(message, '^%[string "war3map%.lua"%]:(%d+): ')
    or string.match(message, "^war3map%.lua:(%d+): ")
  return line and "war3map.lua:" .. line
end

-- A rethrown exception keeps where it was first thrown.
System.Exception.traceback = function (this)
  if this.moonwellWhere ~= nil then return end
  local ok, where = pcall(stackLocations)
  where = ok and where or ""
  this.moonwellWhere = where ~= "" and where or scriptPosition(this.message) or ""
  this.message = withoutPosition(this.message)
end

function MoonwellWhere(e)
  return e.moonwellWhere or ""
end
