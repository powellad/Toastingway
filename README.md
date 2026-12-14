# Toastingway

![Usage](./screenshot.png)

A Dalamud plugin for Final Fantasy XIV that shows toast notifications when you receive items, currencies, crystals, or player commendations.

## Features

* **Tracked categories**
  * **Items**
  * **Crystals**
  * **Currency**: Gil, MGP, seals, Wolf Marks, tomestones, scrips, etc.  
  * **Player Commendations**
* **Three toast display providers**
  * **FFXIV**: built-in quest-style toasts.
  * **Dalamud**: standard Dalamud toasts.
  * **Card**: custom animated cards.

## Commands

| Command | Description |
| --- | --- |
| `/tw` | Toggle the Toastingway configuration window. |
| `/tw anchor` | Toggle the draggable anchor overlay for positioning Card toasts. |
| `/tw resetanchor` | Reset the Card toast anchor back to its default screen position. |
| `/tw test` | Spawn sample toasts across enabled categories using the active provider. |
