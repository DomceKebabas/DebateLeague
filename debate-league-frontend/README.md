# Debate League Frontend

Pilnai funkcionalus React frontend aplikacija debatų platformai su real-time funkcionalumu per SignalR.

## Funkcionalumas

### 🔐 Autentifikacija
- Registracija ir prisijungimas
- JWT autentifikacija
- Automatinis token valdymas

### 👥 Grupių valdymas
- Grupių kūrimas ir valdymas
- Narių kvietimas pagal vartotojo vardą
- Pakvietimo nuorodų generavimas
- Prisijungimas prie grupių su pakvietimo kodu

### 🗳️ Debatų procesas
- **Balsavimas**: Nariai balsuoja už arba prieš debato klausimą
- **Komandų formavimas**: Automatinis komandų formavimas pagal balsus
- **Vadovų pasirinkimas**: Atsitiktinis vadovo pasirinkimas su galimybe atsisakyti
- **Eilės tvarka**: Automatinė eilės tvarka su timeout mechanizmu
  - Vadovas: 2 valandos
  - Nariai: 3 valandos
- **Žodžių limitas**: 1000 žodžių komandai su real-time sekimu
- **Real-time atnaujinimai**: SignalR integruotas realtime komunikacijai

### 🏆 Vertinimas ir reitingai
- AI vertinimas pagal:
  - Turinys/argumentai (2/5 svarba)
  - Struktūra (1/5 svarba)
  - Stilius (1/5 svarba)
  - Teamwork (1/5 svarba)
- Individualūs įvertinimai kiekvienam nariui
- Grupės reitingas
- Globalus reitingas
- Detali statistika (laimėjimai, dalyvavimas, vidutinis įvertinimas)

## Technologijos

- **React 19** - UI framework
- **Axios** - HTTP klientas
- **SignalR** - Real-time komunikacija
- **Tailwind CSS** - Styling
- **Lucide React** - Ikonos

## Spalvų schema

- **Pirminė spalva**: Žalia (#10b981)
- **Antrinė spalva**: Geltona (#fbbf24)
- Šviesūs background su gradientais

## Paleidimas

### Reikalavimai
- Node.js 16+
- npm arba yarn
- Backend API veikiantis ant `http://localhost:5000`

### Instaliacija

```bash
# Įdiegti priklausomybes
npm install

# Paleisti development serverį
npm start

# Paleisti ant http://localhost:3000
```

### Build

```bash
# Sukurti production build
npm run build

# Build bus sukurtas 'build' kataloge
```

## Aplinkos kintamieji

Sukurkite `.env` failą root kataloge:

```env
REACT_APP_API_URL=http://localhost:5000/api
REACT_APP_HUB_URL=http://localhost:5000/chathub
```

## Struktūra

```
src/
├── components/          # Reusable UI komponentai
│   ├── AuthChecker.js
│   ├── Avatar.js
│   ├── Button.js
│   ├── Card.js
│   ├── Input.js
│   ├── Loader.js
│   ├── Modal.js
│   └── Toast.js
├── contexts/           # React Context providers
│   └── AuthContext.js
├── screens/           # Pagrindiniai ekranai
│   ├── LoginScreen.js
│   ├── GroupsScreen.js
│   ├── DebateRoomScreen.js
│   └── LeaderboardScreen.js
├── services/          # API ir išoriniai servisai
│   ├── api.js
│   └── signalr.js
├── utils/             # Helper funkcijos
│   ├── constants.js
│   └── helpers.js
└── App.js            # Pagrindinis App komponentas
```

## Naudojimas

### 1. Registracija/Prisijungimas
- Atidarykite aplikaciją
- Užsiregistruokite su el. paštu, slaptažodžiu ir asmens duomenimis
- Arba prisijunkite su egzistuojančia paskyra

### 2. Grupių valdymas
- Sukurkite naują grupę arba prisijunkite prie esamos
- Pakvieskite narius:
  - Pagal vartotojo vardą
  - Sugeneruokite ir bendrinkite pakvietimo nuorodą
  - Pasidalinkite pakvietimo kodu

### 3. Debatai
1. **Balsavimas**: Kai atsiranda naujas debatas, balsuokite už arba prieš
2. **Komandos**: Po balsavimo komandos formuojamos automatiškai
3. **Argumentavimas**:
   - Laukite savo eilės
   - Pateikite argumentus savo komandai
   - Stebėkite žodžių limitą
4. **Rezultatai**: Po debato AI įvertins ir pateiks rezultatus

### 4. Reitingai
- Peržiūrėkite grupės reitingą
- Peržiūrėkite globalų reitingą
- Stebėkite savo statistiką ir pažangą

## Pagrindiniai komponentai

### AuthContext
Valdo autentifikaciją visoje aplikacijoje:
- Login/Register funkcijos
- Token valdymas
- User state

### API Service
Centralizuotas API komunikacijos sluoksnis:
- Auth endpoints
- Group endpoints
- Debate endpoints
- Team endpoints
- Leaderboard endpoints

### SignalR Service
Real-time komunikacija:
- Debato atnaujinimai
- Naujų argumentų pranešimai
- Eilės pasikeitimai
- Komandų formavimas

## Problemos sprendimas

### Build klaidos
```bash
# Ištrinkite node_modules ir reinstall
rm -rf node_modules package-lock.json
npm install
```

### CORS klaidos
Įsitikinkite, kad backend leidžia `http://localhost:3000` origin.

### SignalR neveikia
- Patikrinkite, ar backend veikia
- Patikrinkite hub URL `.env` faile
- Peržiūrėkite browser console dėl connection klaidų

## Development

### Styling
- Naudokite Tailwind utility klases
- Custom spalvos apibrėžtos `tailwind.config.js`
- Global styles `index.css`

### State valdymas
- Local state su React useState
- Global state su Context API
- No external state management library

### Code formatavimas
Rekomenduojama naudoti Prettier:
```bash
npm install --save-dev prettier
npx prettier --write "src/**/*.{js,jsx,json,css}"
```

## Licencija

MIT

## Kontaktai

Problemos ar klausimai? Sukurkite issue GitHub repository.
