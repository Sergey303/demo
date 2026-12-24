import { defineQueryBinding } from "../runtime/queryRuntime";
import { scheduleRuleControllerListTransportMetadata } from "./scheduleRuleControllerListTransport.transport.generated";
import type { ListScheduleRuleRequest } from "../schedulerules/types/ListScheduleRuleRequest.generated";import type { ListScheduleRuleResult } from "../schedulerules/types/ListScheduleRuleResult.generated";
export const scheduleRuleControllerListQuery = defineQueryBinding<{ request: ListScheduleRuleRequest; }, ListScheduleRuleResult>({
  endpointKey: "get:/api/schedulerules",
  transportMetadata: scheduleRuleControllerListTransportMetadata,
  realtimeLinks: [],
  availability: {"featureKeys": [], "policyKeys": ["ScheduleRule.Read"], "capabilityKeys": [], "providerKeys": [], "environmentScopes": [], "disabledReasonKey": null},
  errorRefs: [],
});
