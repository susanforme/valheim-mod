# Hunter_Legacy 本地版

本地移植基于 Dreanegade 的原版。单机安装本包、BepInEx、ValheimCommon 1.0.6 和 YamlDotNet 16.3.1。开房及专服要求服务器和所有玩家安装相同版本。请移除同名原版 DLL。

简繁中文共用中文，其他语言显示英文。玩法按服务器配置执行。生成详细配置的开关需要重启。外部定义文件的增删需要重启服务端。原作者说明保留如下。

---

![Hunter_Legacy](https://i.ibb.co/9SNcjdR/Hunter-Logo.png)

---

<p align="center">
  <a href="https://distantorigins.pages.dev/"><img src="https://distantorigins.pages.dev/thunderstore/buttons/wiki.svg" width="39%"></a>
  <a href="https://discord.gg/T7JdRBwF4S"><img src="https://distantorigins.pages.dev/thunderstore/buttons/discord.svg" width="39%"></a>
  <a href="https://thunderstore.io/c/valheim/p/treextr/PathOfValheiman/"><img src="https://distantorigins.pages.dev/thunderstore/buttons/pov.svg" width="20%"></a>
</p>

---

# Hunter Legacy

**Hunter Legacy** introduces a structured progression of hunter armor and weapons across the biomes of Valheim.  
With a diverse arsenal of weapons, unique ranged combat mechanics, and dedicated crafting stations, the mod offers a complete path to mastering the art of marksmanship.

## 🛡️ **Armor**

Armor sets are divided into two main paths, each offering a distinct playstyle.

---

### Archer Sets
Specialized armor designed for bow combat.

![Hunter_Legacy](https://i.ibb.co/KpM0bWDM/Hunter-Armor-Bows.png)

---

### Crossbowman Sets
Dedicated armor designed for crossbow combat.

![Hunter_Legacy](https://i.ibb.co/pBrvXr8T/Hunter-Armor-Crossbows.png)

---

## 🎯 **Ranged Weapons**

**Hunter Legacy** introduces various types of bows and crossbows with distinct progression paths designed to expand ranged combat throughout the biomes.

---

### 🏹 **Bow Types**

All bows in Hunter Legacy are now divided into **three distinct categories**, each offering a different approach to bow combat with its own custom animations:

- **Light Bows** — built around mobility and rapid consecutive shots, allowing you to maintain a fast pace in combat.

- **Medium Bows** — follow the classic bow approach, offering familiar and straightforward draw-and-release combat.

- **Heavy Bows** — feature a multi-stage draw system. After reaching the normal full draw, the bow can be held longer to progress through additional draw stages, dealing significantly more damage with each stage reached.

In addition, **all bows now feature their own secondary attacks**, designed to emphasize or complement the playstyle of each weapon.

![Hunter_Legacy](https://i.ibb.co/VWN0ws1w/Hunter-Main-Bows.png)

> Together, these systems make bow combat more diverse, moving beyond the more uniform approach of vanilla bow gameplay.

---

### 🔗 **Weapon Progression**

Hunter Legacy introduces two distinct crafting paths for bows and crossbows:

- 1️⃣ **Classic Progression** — you can craft independent bows and crossbows directly in each biome.

  >These offer unique stats, appearances, and playstyles, giving you freedom of choice at every stage.

- 2️⃣ **EVO Progression** — alongside the Classic line, to forge a new bow or crossbow, you must use the previous one as a core ingredient.

  >This creates a true *evolution chain*, where each weapon carries the legacy of the last and grows in power as you advance through the biomes.

This dual system allows hunters to decide their path: switch between biome-specific crafts, each providing a fresh identity and combat experience, or commit to a single evolving weapon that grows stronger with you.

![Hunter_Legacy](https://i.ibb.co/dw5LXtz5/Hunter-EVO-Crossbows.png)
![Hunter_Legacy](https://i.ibb.co/Lss7Z5B/Hunter-EVO-Bows.png)

> Following an **EVO chain**, your starter bow or crossbow from the Black Forest can ultimately evolve into a mighty endgame weapon, keeping your journey consistent and rewarding.

---

## 🤜 **Wrist Crossbows**

A completely new weapon type has been added — **Wrist Crossbows**.

These compact crossbows are worn directly on the forearm and equipped in the **offhand slot**, allowing you to use them **alongside any one-handed weapon**. A dedicated, configurable attack key lets you fire your Wrist Crossbow while keeping full access to your main-hand weapon.

> By default, press **Alt + Right Mouse Button** or **Mouse3** to perform an offhand attack.  
> These controls can be changed in the **Config Manager**.

Wrist Crossbows use standard **Bolts** and retain the precision of a regular crossbow. Their compact size comes with slightly reduced damage, but they remain deadly ranged weapons capable of providing immediate firepower whenever distance is needed.

Wrist Crossbows come in a variety of designs, with some featuring distinctive mechanics that set them apart even from conventional crossbows.

![Hunter_Legacy](https://i.ibb.co/TBf5r3rN/Hunter-Wrist-Crossbows.png)

> **Offhand weapons introduce an entirely new combat option to Valheim** — combine melee and ranged combat without switching weapons, maintaining the mobility and offensive power of your main-hand weapon while turning your free hand into an additional source of ranged firepower.

---

## 🔱 Slingshots  
A new ranged weapon type has been added — Slingshots, dealing primarily blunt damage and using their own dedicated Slingshots skill.  

- **Primary Attack:** a quick single shot with shorter range and lower damage than bows, but with a faster draw, making it well-suited for mid-range engagements.  
- **Secondary Attack:** fires three pellets at once with reduced accuracy, offering strong performance at medium-to-close range.  

A new ammunition type has also been introduced — **Pellets**, crafted at a more accessible cost compared to arrows.

![Hunter_Legacy](https://i.ibb.co/d0qnpf1r/Hunter-Slingshots.png)

>The earliest slingshot from **Meadows**, along with the first **Stone Pellet**, can be crafted directly at the **Workbench**.  
>Their recipes are also available at the **Hunter Table** and **Munition Bench** for convenience.

---

## 🎯 **Technique System**

A new system called **Techniques** introduces special combat abilities for Archers and Crossbowmen, activated by wearing the three main pieces of a corresponding armor set — Head, Chest, and Legs.

While a Technique is active, successful hits against enemies with the corresponding weapon type build its progress. Once the required number of hits is reached, the Technique becomes **Ready** and is automatically triggered by your next corresponding attack.

- **Archer — Phantom Arrow** — the next bow attack does not consume an Arrow.
- **Crossbowman — Rapid Reload** — the next crossbow attack is followed by an instant reload.

Technique builds can be further improved through **Quivers** and **Trinkets**. Quivers occupy their own equipment slot and provide bonuses related to Technique progression, while certain Trinkets add additional effects whenever either Technique is triggered.

<details>
<summary><b>📘 Technique System — Quick Guide (Click to expand)</b></summary>

<br>


`What are Techniques?`

Techniques are special combat abilities available to **Archers** and **Crossbowmen**.

Successful hits against enemies with the corresponding weapon type build Technique progress. Once enough hits have been landed, the Technique becomes **Ready** and affects your next corresponding attack.


`How do I activate a Technique?`

A Technique is activated by wearing the **Head, Chest, and Legs** from a corresponding Archer or Crossbowman armor set.

Archer sets activate the **Archer Technique**, while Crossbowman sets activate the **Crossbowman Technique**.


`How does Technique progress work?`

Your Technique progress is displayed as an **X/Y counter** in the lower-left part of the screen.

**X** represents your current progress, while **Y** represents the number of successful hits required to ready the Technique.

By default, both Techniques require **5 successful hits**.

Only successful hits against **enemies** with the corresponding weapon type count toward progress. Hitting terrain, structures, or other objects does not increase it:

- **Archer** — hits with Arrows fired from Bows.
- **Crossbowman** — hits with Bolts fired from Crossbows.


`What happens when a Technique becomes Ready?`

Once **X reaches Y**, the Technique becomes **Ready**.

A Ready Technique is automatically used on your next corresponding attack. After it triggers, its progress resets and a new cycle begins.


`What is Phantom Arrow?`

**Phantom Arrow** is the Archer Technique.

When it is Ready, your next bow attack does not consume an Arrow.


`What is Rapid Reload?`

**Rapid Reload** is the Crossbowman Technique.

When it is Ready, your next crossbow attack is followed by an **instant reload**, allowing you to prepare the next shot immediately.


`Does a Ready Technique expire?`

No. Once a Technique becomes **Ready**, it remains ready until you perform the corresponding attack.

This allows you to prepare a Technique in advance and save it for the moment when you actually want to use it.


`What are Quivers?`

**Quivers** are specialized equipment worn in their own separate slot.

In addition to their other stats, Quivers can improve Technique progression. For example, a Quiver may reduce the number of successful hits required to ready a Technique from **5 to 4**.


`What are Technique Trinkets?`

**Technique Trinkets** are specialized items equipped in the **Trinket slot** that provide an additional effect whenever either Technique is triggered.

This effect is applied alongside the Technique itself. For example, triggering Rapid Reload may also grant a temporary buff provided by your equipped Technique Trinket.

Because a Ready Technique does not expire, these additional effects can be prepared in advance and activated when you choose to perform the triggering attack.


`Can Techniques be customized?`

Yes. Technique activation sources, required hit modifiers, and additional on-trigger effects can be customized through the configuration.

---

</details>

> Techniques reward consistent accuracy while giving you control over when their benefits are used. Quivers and Trinkets further expand the system, allowing different equipment combinations to change how quickly Techniques become available and what happens when they trigger.

## 🔧 Configuration

The Technique System includes **3 main configuration sections**, allowing you to customize its behavior.

***General***  
Controls the overall behavior of the Technique System, including the base number of successful hits required to ready each Technique.

***UI***  
Adjusts how Technique progress is visually displayed on the screen.

***Sources***  
Allows you to customize which items and status effects activate Techniques, modify the number of hits required to ready them, or provide additional effects when a Technique triggers.

---

## 🔨 **Crafting Station**

A dedicated crafting station, the **Hunter Table**, enhanced by three unique extensions, is used to craft all new hunter equipment.  

Alongside it stands the **Munitions Bench**, where arrows, bolts, throwing knives, and bombs are crafted.

![Hunter_Legacy](https://i.ibb.co/DgSfSWNJ/Hunter-Stations.png)


---

## 🌍 Translations

| Available Languages |
| --- |
| English |
| 中文 |

---

## 🙏 **Credit & Thanks**

Special thanks to:

  
- **Insanity** — for his dedicated testing throughout all stages, and for his invaluable ideas and feedback during development
- **Distant Origins community** — for being part of this journey and supporting the project
  
and  
  
- **Azumatt** — for his tutorial material
- **MidnightsFX**, **Hugo The Dwarf** — for their help and guidance  
 
---

## ⚠️ Usage & Monetization

### Asset & Code Usage

You are welcome to use this mod in modpacks and create compatibility patches to resolve unintended conflicts with other mods, as well as custom configuration, balance, or localization patches, provided that the original mod remains a required dependency.

Extracting, copying, modifying, or redistributing this mod or any of its resources is not permitted.

Code, assets, prefabs, or other resources from this mod may not be incorporated into another mod, DLL, or project.

### Monetization

This mod is **free** and was created for the enjoyment of the community.

Please do not use this mod or its content in monetized contexts.

This includes:

- Selling access to features or content from the mod
- Offering them as rewards for donations or paid services

💬 I’m always open to discussion and collaboration — thank you for respecting the time and effort behind this work.

---

## ☕ **Donations & Tips**

> *I'm a 34-year-old teacher who creates mods in my free time simply because I enjoy it and love bringing new experiences to Valheim. Everything I make is a passion project. If you ever feel like leaving a little something, you can support me here ❤️*

<p align="center">
  <a href="https://www.patreon.com/cw/Dreanegade"><img src="https://distantorigins.pages.dev/thunderstore/buttons/patreon.svg" width="49%"></a>
  <a href="https://www.paypal.com/donate/?hosted_button_id=BYEJ7PT3T3DA4"><img src="https://distantorigins.pages.dev/thunderstore/buttons/paypal.svg" width="49%"></a>
</p>

---

[![Valheim Server Hosting](https://distantorigins.pages.dev/thunderstore/banners/dathost.svg)](https://dathost.net/r/dreanegade/valheim-server-hosting)

---