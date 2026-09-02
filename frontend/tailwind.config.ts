import type { Config } from "tailwindcss";

const config: Config = {
  content: ["./app/**/*.{ts,tsx}", "./components/**/*.{ts,tsx}"],
  theme: {
    extend: {
      colors: {
        ink: "#1B2436",       // primary text / headers
        slate: {
          850: "#232E44"
        },
        civic: {
          navy: "#1E2A47",     // primary brand
          teal: "#0E7C7B",     // accent - collections, positive
          amber: "#C97A2B",    // accent - pending/warning, echoes municipal seal tones
          rose: "#B94A48",     // void/error
          mist: "#F4F6F8"      // page background
        }
      },
      fontFamily: {
        display: ["'IBM Plex Sans'", "system-ui", "sans-serif"],
        body: ["'Inter'", "system-ui", "sans-serif"],
        mono: ["'IBM Plex Mono'", "monospace"]
      }
    }
  },
  plugins: []
};
export default config;
