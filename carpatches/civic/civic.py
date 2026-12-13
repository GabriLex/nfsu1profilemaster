import shutil
import os

# Inserisci qui il nome o il percorso completo del tuo file di salvataggio
SAVE_FILE = "name_autosave.ugd"

# Dizionario con offset e relativi byte da iniettare
PATCHES = {
    0x07680: "27 00 00 DB 26 00 00 00 00 00 00 01 00 00 01 00",
    0x07690: "00 00 00 00 00 00 00 02 00 00 00 00 00 00 00 00",
    0x06300: "00 00 00 0D 00 00 00 01 00 00 00 00 00 00 00 4D",
    0x06310: "C0 90 02 FF 00 00 00 00 01 02 03 04 05 00 07 08",
    0x06630: "00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 CC",
    0x06640: "7C 0D 43 00 00 00 00 00 00 00 00 26 92 7D 30 01",
    0x065E0: "00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00",
    0x06400: (
        "00 00 00 00 00 00 00 C7 60 82 B5 A6 D5 F2 A1 A7 "
        "3C FA DB 9C 65 9A 97 6F A1 60 34 81 55 21 D7 00 "
        "00 00 00 E9 1C 2A D7 1D A1 24 D7 07 AB 93 BC 60 "
        "89 7D BC 51 B7 16 DE 00 00 00 00 7D BD 1D 55 10 "
        "AD A2 D5 55 C3 8D BA 0B FE BA E9 88 33 C4 BC 68 "
        "8E A3 53 DB DC D1 87 CC 13 49 56 2D 06 E2 E7 4F "
        "5E B1 66 22 EC 8E 98 1F 5C 5D CA 12 7D DF D8 00 "
        "00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 E5"
    ),
    0x06380: (
        "00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 0B "
        "0B 0B 0B 0B 0B 00 0B 0B 0B 0B 0B 00 0B 0B 0B 18 "
        "0B 1A 0B 0B 0B 0B 0B 0B 0B 00 00 00 00 1B 00 00"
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
