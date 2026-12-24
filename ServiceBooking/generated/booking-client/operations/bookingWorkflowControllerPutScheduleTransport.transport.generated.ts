import { defineEndpointTransport } from "../runtime/transportRuntime";
import type { EndpointTransportBindingMetadata } from "../runtime/transportTypes";
import metadataJson from "./data/bookingWorkflowControllerPutScheduleTransport.metadata.generated.json";
import type { ScheduleInput } from "../booking-workflow/types/ScheduleInput.generated";import type { ScheduleView } from "../booking-workflow/types/ScheduleView.generated";
export const bookingWorkflowControllerPutScheduleTransportMetadata = metadataJson as EndpointTransportBindingMetadata;

export const bookingWorkflowControllerPutScheduleTransport = defineEndpointTransport<ScheduleInput, ScheduleView>(bookingWorkflowControllerPutScheduleTransportMetadata);
