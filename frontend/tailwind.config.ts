import type { Config } from "tailwindcss";

const config: Config = {
  content: ["./app/**/*.{ts,tsx}", "./components/**/*.{ts,tsx}"],
  theme: {
    extend: {
      colors: {
        ink: "#26192D",       // primary text / headers
        slate: {
          850: "#232E44"
        },
        civic: {
          navy: "#3B0D50",     // deep purple brand
          teal: "#A34A84",     // magenta brand accent
          amber: "#C97A2B",    // accent - pending/warning, echoes municipal seal tones
          rose: "#B94A48",     // void/error
          mist: "#F7F3F8"      // page background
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
