# Warrior_Glory 本地版

本地移植基于 Dreanegade 的原版。单机安装本包、BepInEx、ValheimCommon 1.0.6 和 YamlDotNet 16.3.1。开房及专服要求服务器和所有玩家安装相同版本。请移除同名原版 DLL。

简繁中文共用中文，其他语言显示英文。玩法按服务器配置执行。生成详细配置的开关需要重启。外部定义文件的增删需要重启服务端。原作者说明保留如下。

---

![Warrior_Glory](https://i.ibb.co/rfF9JCL4/Warrior-Logo.png)

---

<p align="center">
  <a href="https://distantorigins.pages.dev/"><img src="https://i.ibb.co/SwRhjJrN/Distant-Origins-Wiki.png" width="46%"></a>
  <a href="https://discord.gg/T7JdRBwF4S"><img src="https://i.ibb.co/v4XM77Nh/Distant-Origins-Discord.png" width="46%"></a>
  <a href="https://thunderstore.io/c/valheim/p/treextr/PathOfValheiman/"><img src="https://i.ibb.co/bkhBLjM/Distant-Origins-Pov.png" width="6.83%"></a>
</p>


---


# Warrior Glory

**Warrior Glory** introduces a structured progression of melee armor and weapons across the biomes of Valheim.  
With a completely new arsenal of weapons, unique fighting styles, and dedicated crafting stations, the mod offers a complete path to mastering the art of melee combat.

## 🛡️ **Armor**

Armor sets are divided into three main categories, each offering a distinct playstyle.

---

### Heavy Armor Sets
Reinforced armor designed for maximum protection.

![Warrior_Glory](https://i.ibb.co/VcGFX1LK/Warrior-Armor-Heavy.png)

---

### Medium Armor Sets 
Balanced armor combining protection and mobility.

![Warrior_Glory](https://i.ibb.co/Rkc0zBt5/Warrior-Armor-Medium.png)

---

### Light Armor Sets 
Lightweight armor designed for mobility and fast-paced combat.

![Warrior_Glory](https://i.ibb.co/7tVmRxS1/Warrior-Armor-Light.png)


---

## ⚔️ **Melee Weapons**

Every weapon in **Warrior Glory** features a completely unique moveset with entirely new animations, offering distinct fighting styles and bringing fresh gameplay experiences to melee combat in Valheim.


---


### Spears

Long-reaching spears designed for true spear combat, keeping enemies at a distance with precise thrusts and sweeping attacks.

![Warrior_Glory](https://i.ibb.co/fGDth7f0/Warrior-Spears.png)

---

### Gladius

Short swords designed for close-quarters combat, focusing on quick and precise thrusting attacks.

![Warrior_Glory](https://i.ibb.co/cSX3XgHW/Warrior-Gladius.png)

---

### Chakrams

Deadly circular blades combining fast melee attacks with the ability to throw them using a secondary attack.

![Warrior_Glory](https://i.ibb.co/sv02Vzyb/Warrior-Chakrams.png)

> **Chakrams** have their own dedicated skill.

---

### Greatclubs

Massive two-handed weapons that deliver devastating blows through raw strength and crushing power.

![Warrior_Glory](https://i.ibb.co/zTxNwGRL/Warrior-Clubs-Heavy.png)

---

### Katanas

Elegant swords focused on swift, precise strikes and fluid combat.

![Warrior_Glory](https://i.ibb.co/6chnNWQx/Warrior-Katanas-Heavy.png)

---

### Scythes

Two-handed curved blades offering a distinctive fighting style with wide, sweeping attacks.

![Warrior_Glory](https://i.ibb.co/4w46fhG2/Warrior-Scythes-Heavy.png)

> **Scythes** have their own dedicated skill.

---

### Twin Daggers

Paired daggers designed for fast, aggressive close-range combat with rapid slashing attacks.

![Warrior_Glory](https://i.ibb.co/Myrx4g9s/Warrior-Daggers-Dual.png)

---

### Claws

Deadly claw weapons built for relentless close-range combat with quick, ferocious strikes.

![Warrior_Glory](https://i.ibb.co/TMdJZ8Mx/Warrior-Claws-Dual.png)

---

### Throwing Weapons

Throwing Knives, Shurikens, and Javelins are equipped in the **offhand slot**, allowing you to use them **alongside any one-handed weapon**. A dedicated, configurable attack key lets you throw these weapons without interrupting your main-hand combat.

> By default, press **Alt + Right Mouse Button** or **Mouse3** to perform an offhand attack.  
> These controls can be changed in the **Config Manager**.

**Throwing Knives and Shurikens**

![Warrior_Glory](https://i.ibb.co/21r5RdnS/Warrior-Offhand-Throwing.png)

**Javelins**

![Warrior_Glory](https://i.ibb.co/qbd9VNF/Warrior-Javelins.png)

> **Throwing Weapons** have their own dedicated skill.

---



## ⚔️ **Technique System**

A system called **Techniques** introduces special combat abilities for Heavy, Medium, and Light warriors, activated by wearing the three main pieces of a corresponding armor set — Head, Chest, and Legs.

While a Technique is active, successful melee hits against enemies build its progress. Once the required number of hits is reached, the Technique becomes **Ready** and is automatically triggered by your next successful melee attack.

- **Heavy — Suppression** — the next successful melee attack guarantees a stagger.
- **Medium — Discipline** — the next successful melee attack restores the stamina spent on that attack.
- **Light — Execution** — the next successful melee attack deals double damage.

Technique builds can be further improved through **Gear** and **Trinkets**. Certain Gear pieces provide bonuses related to Technique progression, while specialized Trinkets add additional effects whenever a Technique is triggered.

<details>
<summary><b>📘 Technique System — Quick Guide (Click to expand)</b></summary>

<br>


`What are Techniques?`

Techniques are special combat abilities available to **Heavy**, **Medium**, and **Light** warriors.

Successful melee hits against enemies build Technique progress. Once enough hits have been landed, the Technique becomes **Ready** and affects your next successful melee attack.


`How do I activate a Technique?`

A Technique is activated by wearing the **Head, Chest, and Legs** from a corresponding armor set.

- **Heavy Armor** activates **Suppression**.
- **Medium Armor** activates **Discipline**.
- **Light Armor** activates **Execution**.

Certain special armor sets may activate a Technique associated with a different armor category.


`How does Technique progress work?`

Your Technique progress is displayed as an **X/Y counter** in the lower-left part of the screen.

**X** represents your current progress, while **Y** represents the number of successful hits required to ready the Technique.

By default, all three Techniques require **12 successful hits**.

Only successful melee hits against **enemies** count toward progress. Missed attacks and hits against terrain, structures, or other objects do not increase it.

All melee weapon types can contribute to Technique progress.


`What happens when a Technique becomes Ready?`

Once **X reaches Y**, the Technique becomes **Ready**.

A Ready Technique is automatically used on your next successful melee hit. Missed attacks do not consume it.

After it triggers, its progress resets and a new cycle begins.


`What is Suppression?`

**Suppression** is the Heavy Warrior Technique.

When it is Ready, your next successful melee attack **guarantees a stagger** on the enemy.


`What is Discipline?`

**Discipline** is the Medium Warrior Technique.

When it is Ready, your next successful melee attack **restores the stamina spent on that attack**, effectively making it free of stamina cost.


`What is Execution?`

**Execution** is the Light Warrior Technique.

When it is Ready, your next successful melee attack deals **double damage**.


`Does a Ready Technique expire?`

No. Once a Technique becomes **Ready**, it remains ready until you successfully hit an enemy with a melee attack.

This allows you to prepare a Technique in advance and save it for the moment when you actually want to use it.


`How does Gear improve Techniques?`

Certain **Gear** pieces provide bonuses that improve Technique progression by reducing the number of successful hits required to ready a Technique.

For example, a Gear bonus may reduce the required number of hits from **12 to 11**, allowing the Technique to become available more frequently.


`What are Technique Trinkets?`

**Technique Trinkets** are specialized items equipped in the **Trinket slot** that provide an additional effect whenever a Technique is triggered.

This effect is applied alongside the Technique itself. For example, triggering Execution may also grant a temporary buff provided by your equipped Technique Trinket.

Because a Ready Technique does not expire, these additional effects can be prepared in advance and activated when you land the triggering attack.


`Can Techniques be customized?`

Yes. Technique activation sources, required hit modifiers, and additional on-trigger effects can be customized through the configuration.

---

</details>

> Techniques reward consistent melee combat while allowing you to prepare powerful attacks for the right moment. Gear and Trinkets further expand the system, allowing different equipment combinations to change how quickly Techniques become available and what happens when they trigger.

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

A dedicated crafting station, the **Warrior Forge**, enhanced by three unique extensions, is used to craft all new warrior equipment.  

![Warrior_Glory](https://i.ibb.co/YJfRp9B/Warrior-Stations.png)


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

<a href="https://www.patreon.com/cw/Dreanegade">
  <img src="https://i.ibb.co/vx75ycy1/Patreon-Button.png" width="50%">
</a>

<a href="https://www.paypal.com/donate/?hosted_button_id=BYEJ7PT3T3DA4">
  <img src="https://i.ibb.co/1GFfs0dD/Pay-Pal-Button.png" width="50%">
</a>

---

[![Valheim Server Hosting](https://i.ibb.co/mrbJDxK2/Dat-Host.png)](https://dathost.net/r/dreanegade/valheim-server-hosting) 

---