import { defineConfig } from "cf/config";

export default defineConfig({
	worker: {
		name: "payments",
		compatibilityDate: "2026-12-21",
		entrypoint: "src/index.ts",
		observability: {
			enabled: true,
			traces: {
				enabled: true,
			},
		},
	},
});
