import { defineEndpointTransport } from "../runtime/transportRuntime";
import type { EndpointTransportBindingMetadata } from "../runtime/transportTypes";
import metadataJson from "./data/bookingWorkflowControllerMeTransport.metadata.generated.json";
import type { AccountView } from "../booking-workflow/types/AccountView.generated";
export const bookingWorkflowControllerMeTransportMetadata = metadataJson as EndpointTransportBindingMetadata;

export const bookingWorkflowControllerMeTransport = defineEndpointTransport<void, AccountView>(bookingWorkflowControllerMeTransportMetadata);
