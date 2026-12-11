-- Moonwell's insertion-ordered Dictionary, linked after moonwell.lua only when the map class sets OrderedDictionaries. CSharp.lua's
-- Dictionary of primitive, string and plain object keys is the Lua table of those keys, which Lua walks in the order of its hash
-- (a foreach over it lists the entries in an order that changes with the keys and the insertions, where .NET lists them in the order they
-- were added, and fills the place a removed one left first). This one keeps its entries in an array as .NET's does: Add takes the
-- next place, or the place the last Remove freed (the freed places are a list, the last removed first), and a foreach, Keys and Values
-- walk the places in order. A table of key to place makes a lookup one table read, as the plain Dictionary's. A Dictionary with
-- a comparer, or with a key type that has its own GetHashCode, is CSharp.lua's ArrayDictionary, which keeps the same order, and stays.
-- Same as the plain Dictionary: a foreach over a Dictionary that is added to or removed from, or a value set, throws
-- InvalidOperationException; a nil value is kept; a NaN key stops the script (Lua cannot key a table by it).
local System = System
local define = System.define
local throw = System.throw
local each = System.each
local throwFailedVersion = System.throwFailedVersion
local hasHash = System.hasHash
local EqualityComparer = System.EqualityComparer
local ArgumentNullException = System.ArgumentNullException
local ArgumentException = System.ArgumentException
local KeyNotFoundException = System.KeyNotFoundException
local checkIndexAndCount = System.checkIndexAndCount

local select = select
local type = type
local getmetatable = getmetatable
local setmetatable = setmetatable

-- The key of a place that holds no entry.
local HOLE = {}

-- Entries are in e: the key of place i is e[2 * i - 1] and its value e[2 * i]; a freed place has HOLE for its key and the next
-- freed place (0 for none) in its value. ix is key to place, n the count, top the last place used, free the first freed place,
-- ver the version a foreach checks.
local function init(this)
  this.e, this.ix, this.n, this.top, this.free, this.ver = {}, {}, 0, 0, 0, 0
end

local function insert(this, key, value)
  local e, i = this.e, this.free
  if i ~= 0 then
    this.free = e[2 * i]
  else
    i = this.top + 1
    this.top = i
  end
  e[2 * i - 1] = key
  e[2 * i] = value
  this.ix[key] = i
  this.n = this.n + 1
  this.ver = this.ver + 1
end

local function add(this, key, value)
  if key == nil then throw(ArgumentNullException("key")) end
  if this.ix[key] ~= nil then throw(ArgumentException("key already exists")) end
  insert(this, key, value)
end

local function remove(this, key)
  if key == nil then throw(ArgumentNullException("key")) end
  local ix = this.ix
  local i = ix[key]
  if i == nil then
    return false
  end
  local e = this.e
  ix[key] = nil
  e[2 * i - 1] = HOLE
  e[2 * i] = this.free
  this.free = i
  this.n = this.n - 1
  this.ver = this.ver + 1
  return true
end

local KeyValuePairMembers = getmetatable(System.KeyValuePair(System.Int32, System.Int32))

local function isKeyValuePair(t)
  return getmetatable(getmetatable(t)) == KeyValuePairMembers
end

local function getCount(this)
  return this.n
end

-- kind: nil the pairs, 1 the keys, 2 the values.
local Enumerator = define("Moonwell.OrderedDictionaryEnumerator", {
  getCurrent = System.getCurrent,
  Dispose = System.emptyFn,
  MoveNext = function (this)
    local dict = this.dict
    if this.version ~= dict.ver then
      throwFailedVersion()
    end
    local e, i, top = dict.e, this.index, dict.top
    repeat
      i = i + 1
    until i > top or e[2 * i - 1] ~= HOLE
    this.index = i
    local kind = this.kind
    if i > top then
      if kind == 1 then
        this.current = dict.__genericTKey__:default()
      elseif kind == 2 then
        this.current = dict.__genericTValue__:default()
      else
        this.current = setmetatable({ dict.__genericTKey__:default(), dict.__genericTValue__:default() }, dict.__genericT__)
      end
      this.index = top
      return false
    end
    if kind == 1 then
      this.current = e[2 * i - 1]
    elseif kind == 2 then
      this.current = e[2 * i]
    else
      this.current = setmetatable({ e[2 * i - 1], e[2 * i] }, dict.__genericT__)
    end
    return true
  end
})

local function enumerator(dict, kind)
  return setmetatable({ dict = dict, version = dict.ver, index = 0, kind = kind }, Enumerator)
end

local Collection = define("Moonwell.OrderedDictionaryCollection", function (T)
  return {
    base = { System.ICollection_1(T), System.IReadOnlyCollection_1(T), System.ICollection },
    __genericT__ = T
  }
end, {
  __ctor__ = function (this, dict, kind)
    this.dict = dict
    this.kind = kind
  end,
  getCount = function (this)
    return this.dict.n
  end,
  Contains = function (this, v)
    if this.kind == 2 then
      return this.dict:ContainsValue(v)
    end
    return this.dict:ContainsKey(v)
  end,
  GetEnumerator = function (this)
    return enumerator(this.dict, this.kind)
  end
}, 1)

local ArrayDictionary = System.ArrayDictionary

-- Adds what a collection of pairs holds, in its order.
local function addRange(this, dictionary)
  if dictionary == nil then throw(ArgumentNullException("dictionary")) end
  for _, pair in each(dictionary) do
    add(this, pair[1], pair[2])
  end
end

local function toComparing(this, ...)
  local Comparing = ArrayDictionary(this.__genericTKey__, this.__genericTValue__)
  setmetatable(this, Comparing)
  Comparing.__ctor__(this, ...)
end

local members = {
  getIsFixedSize = System.falseFn,
  getIsReadOnly = System.falseFn,
  __ctor__ = function (this, ...)
    local n = select("#", ...)
    if n == 0 then
      init(this)
    elseif n == 1 then
      local arg = ...
      if type(arg) == "table" and arg.EqualsOf ~= nil then
        toComparing(this, ...)
      else
        init(this)
        if type(arg) == "table" then
          addRange(this, arg)
        end
      end
    else
      local dictionary, comparer = ...
      if comparer ~= nil then
        toComparing(this, ...)
      else
        init(this)
        if type(dictionary) ~= "number" then
          addRange(this, dictionary)
        end
      end
    end
  end,
  AddKeyValue = add,
  Add = function (this, ...)
    local k, v
    if select("#", ...) == 1 then
      local pair = ...
      k, v = pair[1], pair[2]
    else
      k, v = ...
    end
    add(this, k, v)
  end,
  Clear = function (this)
    this.e, this.ix, this.n, this.top, this.free = {}, {}, 0, 0, 0
    this.ver = this.ver + 1
  end,
  ContainsKey = function (this, key)
    if key == nil then throw(ArgumentNullException("key")) end
    return this.ix[key] ~= nil
  end,
  ContainsValue = function (this, value)
    local e = this.e
    if value == nil then
      for i = 1, this.top do
        if e[2 * i - 1] ~= HOLE and e[2 * i] == nil then
          return true
        end
      end
    else
      local comparer = EqualityComparer(this.__genericTValue__).getDefault()
      local equals = comparer.EqualsOf
      for i = 1, this.top do
        local v = e[2 * i]
        if e[2 * i - 1] ~= HOLE and v ~= nil and equals(comparer, value, v) then
          return true
        end
      end
    end
    return false
  end,
  Contains = function (this, pair)
    local key = pair[1]
    if key == nil then throw(ArgumentNullException("key")) end
    local i = this.ix[key]
    if i ~= nil then
      local comparer = EqualityComparer(this.__genericTValue__).getDefault()
      return comparer:EqualsOf(this.e[2 * i], pair[2])
    end
    return false
  end,
  CopyTo = function (this, array, index)
    checkIndexAndCount(array, index, this.n)
    local T, e = this.__genericT__, this.e
    index = index + 1
    for i = 1, this.top do
      local k = e[2 * i - 1]
      if k ~= HOLE then
        array[index] = setmetatable({ k, e[2 * i] }, T)
        index = index + 1
      end
    end
  end,
  RemoveKey = remove,
  Remove = function (this, key, ...)
    -- Remove(key, out value): the out argument is given as nil.
    if select("#", ...) > 0 then
      local found, value = this:TryGetValue(key)
      if found then
        remove(this, key)
      end
      return found, value
    end
    if isKeyValuePair(key) then
      local k, v = key[1], key[2]
      if k == nil then throw(ArgumentNullException("key")) end
      local i = this.ix[k]
      if i ~= nil then
        local comparer = EqualityComparer(this.__genericTValue__).getDefault()
        if comparer:EqualsOf(this.e[2 * i], v) then
          remove(this, k)
          return true
        end
      end
      return false
    end
    return remove(this, key)
  end,
  removeWhere = function (this, match)
    local e, count = this.e, 0
    for i = 1, this.top do
      local k = e[2 * i - 1]
      if k ~= HOLE and match(k, e[2 * i]) then
        remove(this, k)
        count = count + 1
      end
    end
    return count
  end,
  TryAdd = function (this, key, value)
    if key == nil then throw(ArgumentNullException("key")) end
    if this.ix[key] ~= nil then
      return false
    end
    insert(this, key, value)
    return true
  end,
  TryGetValue = function (this, key)
    local i = this.ix[key]
    if i == nil then
      if key == nil then throw(ArgumentNullException("key")) end
      return false, this.__genericTValue__:default()
    end
    return true, this.e[2 * i]
  end,
  getComparer = function (this)
    return EqualityComparer(this.__genericTKey__).getDefault()
  end,
  getCount = getCount,
  get = function (this, key)
    local i = this.ix[key]
    if i == nil then
      if key == nil then throw(ArgumentNullException("key")) end
      throw(KeyNotFoundException())
    end
    return this.e[2 * i]
  end,
  set = function (this, key, value)
    local i = this.ix[key]
    if i ~= nil then
      this.e[2 * i] = value
      this.ver = this.ver + 1
    else
      if key == nil then throw(ArgumentNullException("key")) end
      insert(this, key, value)
    end
  end,
  GetEnumerator = enumerator,
  getKeys = function (this)
    return Collection(this.__genericTKey__)(this, 1)
  end,
  getValues = function (this)
    return Collection(this.__genericTValue__)(this, 2)
  end
}

-- The place of the name is free again: the core system does not define a name twice.
System.Collections.Generic.Dictionary = nil

local ArrayMembers = getmetatable(ArrayDictionary(System.Int32, System.Int32))

local Dictionary = define("System.Collections.Generic.Dictionary", function (TKey, TValue)
  local array
  if hasHash(TKey) then
    array = ArrayMembers
  end
  return {
    base = { System.IDictionary_2(TKey, TValue), System.IDictionary, System.IReadOnlyDictionary_2(TKey, TValue) },
    __genericT__ = System.KeyValuePair(TKey, TValue),
    __genericTKey__ = TKey,
    __genericTValue__ = TValue,
  }, array
end, members, 2)

System.Dictionary = Dictionary
System.Hashtable = Dictionary(System.Object, System.Object)
