# NLGame-p1-pub

## Overview
**NLGame-p1-pub** is a minimalistic Unity game prototype (Proof of Concept) that demonstrates natural language interaction with a virtual pet.  
The game is designed with an extremely simplified user interface to focus on core interaction concepts.

## Gameplay Concept
- The **only** UI elements are:
  - A **User Input Text Field**: where the player types natural language commands.
  - A **Pet Response Text Field**: where the pet displays its replies.
- The rest of the screen shows the **pet inside a room**.
- The player gives commands (e.g., *"Let's play with a ball"*, *"Tell me a joke"*) in natural language, and the pet attempts to follow them.

## Pet Behaviors
- The pet has several internal needs—such as hunger, thirst, sleepiness, bathroom needs, and playfulness.
- Initially, the pet follows commands given by the player, but when any of these needs exceed a certain threshold, the pet may refuse the command and instead request to fulfill its own needs.
- These behaviors demonstrate basic autonomous decision-making and allow the pet to respond dynamically to its changing conditions.

## Technology
- Natural language understanding and decision-making are handled by a **Large Language Model (LLM)** running locally via **Ollama**.
- The LLM acts as the "brain" of the pet, interpreting player input in natural language and deciding appropriate actions.
- Unity communicates with the LLM to process commands and generate responses, enabling flexible and context-aware behavior without predefined rigid scripts.

## Purpose
This game serves as a **minimal viable product (MVP)** and **proof of concept** for:
- Natural language understanding in a game environment.
- Interaction design with minimal UI.
- Building a foundation for expandable pet behaviors.

## Folder Structure
- **Assets/** – Game assets, scripts, prefabs, and scene data.
- **Packages/** – Unity Package Manager configuration.
- **ProjectSettings/** – Unity project configuration settings.

### Assets Notice
This project originally used the **"Animals_FREE"** asset by *ithappy*.  
Due to licensing restrictions, this asset is **not included** in this repository and has been removed from the project files.  
If you wish to run the project exactly as intended, please obtain the asset separately from its original source (e.g., Unity Asset Store) and import it into the `Assets/` folder.
