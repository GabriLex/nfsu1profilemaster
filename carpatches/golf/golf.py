import shutil
import os

# Inserisci qui il nome o il percorso completo del tuo file di salvataggio
SAVE_FILE = "name_autosave.ugd"

# Dizionario con offset e relativi byte da iniettare
PATCHES = {
    0x07680: "27 00 00 40 1F 00 00 00 00 00 00 01 00 00 00 00",
    0x07690: "00 00 00 00 00 00 00 02 00 00 00 00 00 00 00 00",
    0x06300: "00 00 00 0D 00 00 00 01 00 00 00 00 00 00 00 87",
    0x06310: "30 16 00 FF 00 00 00 00 01 02 03 04 05 00 07 08",
    0x06630: "00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 CC",
    0x06640: "7C 0D 43 00 00 00 00 00 00 00 00 26 92 7D 30 01",
    0x065E0: "00 00 00 3F D4 F3 2A 00 00 00 00 00 00 00 00 00",
    0x06400: (
        "00 00 00 00 00 00 10 41 05 39 B7 A0 C7 82 FC 61 "
        "D7 F6 D6 96 C4 66 BC A9 DF B8 F2 7B ED 83 C7 00 "
        "00 00 00 E3 B4 8C C7 17 39 87 C7 41 42 49 B9 9A "
        "20 33 B9 0B 05 8F DE 00 00 00 00 B7 61 E0 54 8A "
        "D8 B9 CD 0F 11 06 BB 0B FE BA E9 C2 CA 79 B9 68 "
        "8E A3 53 D5 3B 9E AC C6 CC 19 FA E7 87 A2 13 89 "
        "29 12 F7 9C 1E 09 35 19 15 2E 6E 4C 55 C7 F6 00 "
        "00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 E5"
    ),
    0x06380: (
        "00 00 00 00 00 00 00 00 00 00 00 00 00 00 77 10 "
        "10 10 10 10 10 00 10 10 10 10 10 00 10 10 10 18 "
        "10 1A 10 10 10 10 10 10 10 00 00 00 00 1B 00 00"
    ),
    0x06200: "18 AA 43 00 00 00 00 D5 EA 52 46 6F D6 56 A3 14",
}

def apply_patches(filepath):
    if not os.path.exists(filepath):
        print(f"Errore: file '{filepath}' non trovato.")
        return

    # Crea una copia di backup prima di modificare
    backup_path = filepath + ".bak"
    shutil.copy2(filepath, backup_path)
    print(f"Backup creato: {backup_path}")

    file_size = os.path.getsize(filepath)

    with open(filepath, "r+b") as f:
        for offset, hex_str in PATCHES.items():
            data = bytes.fromhex(hex_str)
            if offset + len(data) > file_size:
                print(f"Attenzione: offset {hex(offset)} supera la dimensione del file!")
                continue
            f.seek(offset)
            f.write(data)
            print(f"Iniettati {len(data)} byte all'offset {hex(offset)}")

    print("Patch applicate con successo!")

if __name__ == "__main__":
    apply_patches(SAVE_FILE)
