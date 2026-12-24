import { defineEndpointTransport } from "../runtime/transportRuntime";
import type { EndpointTransportBindingMetadata } from "../runtime/transportTypes";
import metadataJson from "./data/scheduleRuleControllerListTransport.metadata.generated.json";
import type { ListScheduleRuleRequest } from "../schedulerules/types/ListScheduleRuleRequest.generated";import type { ListScheduleRuleResult } from "../schedulerules/types/ListScheduleRuleResult.generated";
export const scheduleRuleControllerListTransportMetadata = metadataJson as EndpointTransportBindingMetadata;

export const scheduleRuleControllerListTransport = defineEndpointTransport<{ request: ListScheduleRuleRequest; }, ListScheduleRuleResult>(scheduleRuleControllerListTransportMetadata);
