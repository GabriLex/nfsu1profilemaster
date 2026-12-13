import shutil
import os

# Inserisci qui il nome o il percorso completo del tuo file di salvataggio
SAVE_FILE = "name_autosave.ugd"

# Dizionario con offset e relativi byte da iniettare
PATCHES = {
    0x07680: "27 00 00 1C 25 00 00 00 00 00 00 01 00 00 00 00",
    0x07690: "00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00",
    0x06300: "00 00 00 0D 00 00 00 01 00 00 00 00 00 00 00 6B",
    0x06310: "5D 45 03 FF 00 00 00 00 01 02 03 04 05 00 07 08",
    0x06630: "00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 73",
    0x06640: "5C 3C 43 00 00 00 00 00 00 00 00 26 92 7D 30 01",
    0x065E0: "00 00 00 A3 86 60 2C 00 00 00 00 00 00 00 00 00",
    0x06400: (
        "00 00 00 00 00 00 12 A5 E0 9B C6 04 C2 2F 32 45 "
        "15 FC 6B FA 50 12 9B 8D F8 D5 A6 DF C3 1E 7C 00 "
        "00 00 00 47 8B 27 7C 7B 0F 22 7C 25 E5 3E 01 7E "
        "C3 28 01 EF F0 78 FA 00 00 00 00 9B D6 F4 12 EE "
        "E9 5C 4E F3 FC EF D6 0B FE BA E9 A6 6D 6F 01 68 "
        "8E A3 53 39 C8 49 8B 2A 7D 2D E2 CB BB 0F AE 6D "
        "14 19 34 00 66 ED 12 7D C5 41 56 30 12 51 E1 00 "
        "00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 EA"
    ),
    0x06380: (
        "00 00 00 00 00 00 00 00 00 00 00 00 00 00 77 12 "
        "12 12 12 12 12 00 12 12 12 12 12 00 12 12 12 18 "
        "12 1A 12 12 12 12 12 12 12 00 00 00 00 1B 00 00"
    ),
    0x06200: "18 AA 43 00 00 00 00 5C 1E D2 45 6F D6 56 A3 14",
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
