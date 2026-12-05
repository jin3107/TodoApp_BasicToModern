import { theme, type ThemeConfig } from "antd";

// Ant Design theme. Keep the values in sync with src/scss/_classical-vars.scss (the CSS variables).
export const classicalTokens = {
  light: {
    bg: "#fafafa",
    surface: "#ffffff",
    text: "#0f0f12",
    accent: "#4f46e5",
    accentHover: "#6366f1",
    accentActive: "#4338ca",
    onAccent: "#ffffff",
    divider: "rgba(15, 15, 18, 0.1)",
    success: "#15803d",
    warning: "#b45309",
    danger: "#dc2626",
    shadowSm: "0 1px 2px rgba(15, 15, 18, 0.08)",
    shadowMd: "0 4px 14px rgba(15, 15, 18, 0.08)",
    shadowLg: "0 18px 44px rgba(15, 15, 18, 0.14)",
  },
  dark: {
    bg: "#09090b",
    surface: "#111113",
    text: "#ececf0",
    accent: "#818cf8",
    accentHover: "#a5b4fc",
    accentActive: "#6366f1",
    onAccent: "#0b0b12",
    divider: "rgba(255, 255, 255, 0.1)",
    success: "#4ade80",
    warning: "#fbbf24",
    danger: "#f87171",
    shadowSm: "0 1px 2px rgba(0, 0, 0, 0.5)",
    shadowMd: "0 4px 14px rgba(0, 0, 0, 0.45)",
    shadowLg: "0 18px 44px rgba(0, 0, 0, 0.6)",
  },
} as const;

const fontBody = '"Inter", system-ui, sans-serif';
const fontMono = 'ui-monospace, "SF Mono", SFMono-Regular, "JetBrains Mono", Menlo, Consolas, monospace';

export const getClassicalTheme = (isDark: boolean): ThemeConfig => {
  const t = isDark ? classicalTokens.dark : classicalTokens.light;

  return {
    algorithm: isDark ? theme.darkAlgorithm : theme.defaultAlgorithm,
    token: {
      colorPrimary: t.accent,
      colorPrimaryHover: t.accentHover,
      colorPrimaryActive: t.accentActive,
      colorTextLightSolid: t.onAccent, // text on solid primary buttons / selected items
      colorSuccess: t.success,
      colorWarning: t.warning,
      colorError: t.danger,
      colorInfo: t.accent,
      colorBgContainer: t.surface,
      colorBgElevated: t.surface,
      colorBgLayout: t.bg,
      colorText: t.text,
      colorBorder: t.divider,
      colorBorderSecondary: t.divider,
      colorSplit: t.divider,
      borderRadius: 8,
      borderRadiusSM: 6,
      borderRadiusLG: 12,
      fontFamily: fontBody,
      fontFamilyCode: fontMono,
      boxShadow: t.shadowMd,
      boxShadowSecondary: t.shadowSm,
    },
    components: {
      Button: { borderRadius: 8, fontWeight: 500, primaryShadow: "none", defaultShadow: "none" },
      Input: { borderRadius: 8, colorBgContainer: "transparent" },
      Select: { borderRadius: 8 },
      DatePicker: { borderRadius: 8 },
      Card: { borderRadiusLG: 12, colorBgContainer: t.surface },
      Table: {
        borderRadiusLG: 12,
        headerBg: t.surface,
        headerColor: t.text,
        borderColor: t.divider,
      },
      Tag: { borderRadiusSM: 6 },
      Modal: { borderRadiusLG: 12 },
      Popover: { borderRadiusLG: 10, boxShadowSecondary: t.shadowMd },
      Notification: { borderRadiusLG: 10 },
    },
  };
};
