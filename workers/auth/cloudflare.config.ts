import { bindings, defineConfig } from "cf/config";

export default defineConfig({
	worker: {
		name: "auth",
		compatibilityDate: "2026-12-21",
		entrypoint: "src/index.ts",
		observability: {
			enabled: true,
			traces: {
				enabled: true,
			},
		},
		env: {
			GOOGLE_CLIENT_ID: bindings.text("719548187884-ps8i4gss2gon2u6bfndjh8uc3iqn0i7k.apps.googleusercontent.com"),
			DEV_MODE_HANDICAP: bindings.text("false"),
		},
	},
});
